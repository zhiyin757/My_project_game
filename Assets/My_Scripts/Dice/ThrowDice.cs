using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Throws dynamic rigidbody dice inside a collider box. A gentle torque
/// controller guides each die toward its requested face while it is rolling.
/// </summary>
public class ThrowDice : MonoBehaviour
{
    [Header("Dice")]
    [SerializeField] private GameObject dicePrefab;
    [SerializeField] private PhysicsMaterial dicePhysicsMaterial;
    [SerializeField] private string groundTag = "Ground";
    [SerializeField] private string diceTag = "Dice";
    [SerializeField, Min(0.1f)] private float throwDuration = 2f;
    [SerializeField, Min(0f), Tooltip("Time between launching consecutive dice.")] private float launchInterval = 0.5f;
    [SerializeField, Min(0f), Tooltip("How long each die stays visible after it settles, before shrinking.")]
    private float settledDisplayDuration = 1f;
    [SerializeField, Min(0f)] private float disappearDuration = 1f;

    [Header("Face guidance")]
    [SerializeField, Min(0f)] private float guidanceStartDelay = 0.65f;
    [SerializeField, Min(0f)] private float faceCorrectionStrength = 22f;
    [SerializeField, Min(0f)] private float faceCorrectionDamping = 8f;
    [SerializeField, Min(0f)] private float maxFaceAngularAcceleration = 55f;
    [SerializeField, Min(0f)] private float initialSpinSpeed = 10f;
    [SerializeField, Min(0f)] private float settleSpeed = 0.1f;
    [SerializeField, Min(0f)] private float settleAngularSpeed = 0.25f;
    [SerializeField, Min(0f)] private float quietTimeToSettle = 0.3f;
    [SerializeField, Min(0.1f)] private float maxSettleWait = 8f;
    [SerializeField, Range(0f, 45f)] private float settledFaceTolerance = 12f;

    [Header("Results")]
    [SerializeField] private platformInstaintiate platformController;
    [SerializeField] private HatJumping hatController;

    [Header("Throw box")]
    [Tooltip("Empty transform used only to position the Gizmo box and its colliders. Place it at the box floor center.")]
    [SerializeField] private Transform throwAreaGizmoCenter;
    [Tooltip("Center of the dice landing area. This is independent from the Gizmo box transform.")]
    [SerializeField] private Transform throwAreaCenter;
    [SerializeField, Min(0.1f)] private float throwAreaSideLength = 4f;
    [SerializeField, Min(0.1f)] private float throwAreaHeight = 6f;
    [SerializeField, Min(0.01f)] private float boundaryThickness = 0.2f;
    [SerializeField] private Transform throwStartPoint;
    [SerializeField] private Transform directionReference;
    [SerializeField] private Vector3 localThrowDirection = Vector3.forward;
    [SerializeField, Min(0.01f)] private float throwDistance = 3f;
    [SerializeField] private bool drawThrowArc = true;

    private readonly Stack<GameObject> dicePool = new Stack<GameObject>();
    private readonly List<ActiveDie> activeDice = new List<ActiveDie>();
    private readonly List<GameObject> allDice = new List<GameObject>();
    private readonly List<GameObject> boundaryObjects = new List<GameObject>();
    private Coroutine batchRoutine;
    private bool boundariesCreated;
    private TextRecording textRecording;

    public event Action<bool, int> RollFinished;

    public void SetTextRecording(TextRecording recording)
    {
        textRecording = recording;
    }

    private sealed class ActiveDie
    {
        public GameObject Object;
        public Rigidbody Body;
        public Vector3 BaseScale;
        public Quaternion TargetRotation;
        public int TargetFace;
        public float Age;
        public float QuietTimer;
        public float SettledDisplayTimer;
        public float DisappearTimer;
        public bool IsSettled;
        public bool HasPlayedDisappearSound;
        public bool IsReturned;
    }

    private void Awake()
    {
        if (dicePrefab == null)
        {
            Debug.LogError("Assign a die prefab to ThrowDice.", this);
            enabled = false;
            return;
        }

        if (dicePrefab.GetComponent<Rigidbody>() == null)
        {
            Debug.LogError("The die prefab needs a Rigidbody on its root GameObject.", dicePrefab);
            enabled = false;
        }
    }

    private void OnDisable()
    {
        bool wasRolling = batchRoutine != null;
        if (batchRoutine != null)
        {
            StopCoroutine(batchRoutine);
            batchRoutine = null;
        }

        ReturnAllDiceToPool();
        if (wasRolling)
        {
            RollFinished?.Invoke(false, 0);
        }
    }

    private void OnDestroy()
    {
        DestroyObjects(allDice);
        DestroyObjects(boundaryObjects);
        dicePool.Clear();
    }

    /// <summary>Starts one die per value. Each value must be in the range 1..6.</summary>
    public void RollDice(int[] values)
    {
        if (batchRoutine != null)
        {
            return;
        }

        if (values == null || values.Length == 0)
        {
            RollFinished?.Invoke(false, 0);
            return;
        }

        int[] copy = (int[])values.Clone();
        int total = 0;
        for (int i = 0; i < copy.Length; i++)
        {
            if (copy[i] < 1 || copy[i] > 6)
            {
                Debug.LogWarning("Every die value must be in the range 1..6.", this);
                RollFinished?.Invoke(false, 0);
                return;
            }

            total += copy[i];
        }

        batchRoutine = StartCoroutine(RunBatch(copy, total));
    }

    /// <summary>
    /// Compatibility method for callers that provide face frequencies
    /// (index 0 is face 1, index 5 is face 6).
    /// </summary>
    public void RollValues(int[] counts)
    {
        if (counts == null)
        {
            RollDice(null);
            return;
        }

        List<int> values = new List<int>();
        for (int face = 1; face <= 6; face++)
        {
            int count = face - 1 < counts.Length ? Mathf.Max(0, counts[face - 1]) : 0;
            for (int i = 0; i < count; i++)
            {
                values.Add(face);
            }
        }

        RollDice(values.ToArray());
    }

    public void RollFace(int face)
    {
        RollDice(new[] { face });
    }

    private IEnumerator RunBatch(int[] values, int total)
    {
        if (textRecording != null)
        {
            textRecording.ResetRecording();
        }

        EnsureThrowBox();
        activeDice.Clear();

        Vector3 floorCenter = GetBoxCenter();
        Vector3 landingCenter = ClampToThrowBox(GetLandingCenter(), Vector3.one * 0.18f);
        int columns = Mathf.CeilToInt(Mathf.Sqrt(values.Length));
        int rows = Mathf.CeilToInt(values.Length / (float)columns);
        float side = GetPositiveAreaSideLength();
        float cellWidth = side / columns;
        float cellDepth = side / rows;

        for (int i = 0; i < values.Length; i++)
        {
            int column = i % columns;
            int row = i / columns;
            float x = -side * 0.5f + (column + UnityEngine.Random.Range(0.2f, 0.8f)) * cellWidth;
            float z = -side * 0.5f + (row + UnityEngine.Random.Range(0.2f, 0.8f)) * cellDepth;
            Vector3 targetPosition = landingCenter + GetAreaRight() * x + GetAreaForward() * z;

            Vector3 requestedStartPosition = GetStartPosition() + GetRandomStartOffset();
            Quaternion startRotation = UnityEngine.Random.rotationUniform;
            GameObject die = GetDieFromPool();
            Vector3 baseScale = Vector3.one * 0.33f;
            die.transform.localScale = baseScale;
            die.transform.SetPositionAndRotation(requestedStartPosition, startRotation);

            Rigidbody body = die.GetComponent<Rigidbody>();
            PrepareDynamicBody(body);
            die.SetActive(true);

            Vector3 dieExtents = GetDieBoundsExtents(die);
            Vector3 startPosition = ClampToThrowBox(requestedStartPosition, dieExtents);
            targetPosition = ClampToThrowBox(targetPosition, dieExtents);
            body.position = startPosition;
            targetPosition.y = floorCenter.y + dieExtents.y + 0.015f;
            Vector3 launchVelocity = CalculateLaunchVelocity(startPosition, targetPosition, throwDuration);
            body.AddForce(launchVelocity * body.mass, ForceMode.Impulse);
            ApplyInitialSpin(body);

            activeDice.Add(new ActiveDie
            {
                Object = die,
                Body = body,
                BaseScale = baseScale,
                TargetRotation = GetRotationForFace(startRotation, values[i]),
                TargetFace = values[i]
            });

            if (i < values.Length - 1 && launchInterval > 0f)
            {
                yield return WaitBetweenLaunches(launchInterval);
            }
        }

        float fixedStep = Mathf.Max(0.001f, Time.fixedDeltaTime);
        while (!AreAllDiceReturned())
        {
            yield return new WaitForFixedUpdate();
            UpdateActiveDice(fixedStep);
        }

        activeDice.Clear();
        yield return new WaitForSeconds(0.5f);
        SendTotalToControllers(total);
        batchRoutine = null;
        RollFinished?.Invoke(true, total);
    }

    private IEnumerator WaitBetweenLaunches(float interval)
    {
        float elapsed = 0f;
        float fixedStep = Mathf.Max(0.001f, Time.fixedDeltaTime);
        while (elapsed < interval)
        {
            yield return new WaitForFixedUpdate();
            elapsed += fixedStep;
            UpdateActiveDice(fixedStep);
        }
    }

    private void UpdateActiveDice(float fixedStep)
    {
        for (int i = 0; i < activeDice.Count; i++)
        {
            ActiveDie die = activeDice[i];
            if (die.IsReturned)
            {
                continue;
            }

            if (!die.IsSettled && die.Body == null)
            {
                die.IsSettled = true;
            }

            if (!die.IsSettled)
            {
                die.Age += fixedStep;
                if (die.Age >= guidanceStartDelay)
                {
                    ApplyFaceGuidance(die.Body, die.TargetRotation);
                }

                float angleToTarget = Quaternion.Angle(die.Body.rotation, die.TargetRotation);
                bool isQuiet = die.Body.linearVelocity.sqrMagnitude <= settleSpeed * settleSpeed &&
                               die.Body.angularVelocity.sqrMagnitude <= settleAngularSpeed * settleAngularSpeed &&
                               angleToTarget <= settledFaceTolerance;

                die.QuietTimer = isQuiet ? die.QuietTimer + fixedStep : 0f;
                if (die.QuietTimer >= quietTimeToSettle)
                {
                    SettleDie(die);
                }

                if (!die.IsSettled && die.Age >= maxSettleWait)
                {
                    int actualFace = GetTopFace(die.Body.rotation);
                    if (actualFace != die.TargetFace)
                    {
                        Debug.LogWarning("Physics did not reach the requested die face before timeout; applying a final orientation correction.", die.Object);
                    }

                    SettleDie(die);
                }
            }

            if (die.IsSettled)
            {
                UpdateSettledDieReturn(die, fixedStep);
            }
        }
    }

    private void SettleDie(ActiveDie die)
    {
        if (die.Body != null)
        {
            FreezeAtCurrentPhysicsPose(die.Body);
            ForceRequestedFaceIfNeeded(die);
        }

        die.IsSettled = true;
    }

    private void UpdateSettledDieReturn(ActiveDie die, float fixedStep)
    {
        if (die.Object == null)
        {
            die.IsReturned = true;
            return;
        }

        die.SettledDisplayTimer += fixedStep;
        if (die.SettledDisplayTimer < settledDisplayDuration)
        {
            return;
        }

        if (!die.HasPlayedDisappearSound)
        {
            DiceCollisionSound collisionSound = die.Object.GetComponent<DiceCollisionSound>();
            if (collisionSound != null)
            {
                collisionSound.PlayDisappearSound();
            }

            die.HasPlayedDisappearSound = true;
        }

        die.DisappearTimer += fixedStep;
        float duration = Mathf.Max(0f, disappearDuration);
        float t = duration > 0f ? Mathf.Clamp01(die.DisappearTimer / duration) : 1f;
        die.Object.transform.localScale = Vector3.Lerp(die.BaseScale, Vector3.zero, t);

        if (t >= 1f)
        {
            if (textRecording != null)
            {
                textRecording.RecordDie(die.TargetFace);
            }

            GameObject finishedDie = die.Object;
            die.Object = null;
            die.Body = null;
            die.IsReturned = true;
            ReturnDieToPool(finishedDie, die.BaseScale);
        }
    }

    private bool AreAllDiceReturned()
    {
        for (int i = 0; i < activeDice.Count; i++)
        {
            if (!activeDice[i].IsReturned)
            {
                return false;
            }
        }

        return true;
    }

    private void ForceRequestedFaceIfNeeded(ActiveDie die)
    {
        if (die.Body == null || GetTopFace(die.Body.rotation) == die.TargetFace)
        {
            return;
        }

        // Physics determines the landing pose. Only if the resulting top face
        // is wrong do we correct the final settled orientation to the input.
        die.Body.rotation = GetRotationForFace(die.Body.rotation, die.TargetFace);
    }

    private void PrepareDynamicBody(Rigidbody body)
    {
        body.isKinematic = false;
        body.useGravity = true;
        body.detectCollisions = true;
        body.constraints = RigidbodyConstraints.None;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, initialSpinSpeed * 1.5f);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
    }

    private void ApplyInitialSpin(Rigidbody body)
    {
        Vector3 axis = UnityEngine.Random.onUnitSphere;
        if (axis.sqrMagnitude < 0.001f)
        {
            axis = Vector3.right;
        }

        float inertiaScale = Mathf.Max(0.001f, body.inertiaTensor.magnitude);
        body.AddTorque(axis.normalized * inertiaScale * initialSpinSpeed, ForceMode.Impulse);
    }

    private void ApplyFaceGuidance(Rigidbody body, Quaternion targetRotation)
    {
        Quaternion error = targetRotation * Quaternion.Inverse(body.rotation);
        error.ToAngleAxis(out float angle, out Vector3 axis);
        if (angle > 180f)
        {
            angle -= 360f;
        }

        if (axis.sqrMagnitude < 0.0001f || Mathf.Abs(angle) < 0.1f)
        {
            return;
        }

        Vector3 angularAcceleration = axis.normalized * (angle * Mathf.Deg2Rad * faceCorrectionStrength) -
                                      body.angularVelocity * faceCorrectionDamping;
        angularAcceleration = Vector3.ClampMagnitude(angularAcceleration, maxFaceAngularAcceleration);
        body.AddTorque(angularAcceleration, ForceMode.Acceleration);
    }

    private static void FreezeAtCurrentPhysicsPose(Rigidbody body)
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.useGravity = false;
        body.isKinematic = true;
    }

    private static Vector3 CalculateLaunchVelocity(Vector3 start, Vector3 target, float duration)
    {
        float time = Mathf.Max(0.1f, duration);
        return (target - start - 0.5f * Physics.gravity * time * time) / time;
    }

    private GameObject GetDieFromPool()
    {
        GameObject die = null;
        while (dicePool.Count > 0 && (die = dicePool.Pop()) == null)
        {
            // Skip an object that was destroyed outside the pool.
        }

        if (die == null)
        {
            die = Instantiate(dicePrefab);
            allDice.Add(die);
            ApplyPhysicsMaterial(die);
            SetupCollisionSound(die);
            die.SetActive(false);
        }

        return die;
    }

    private void ReturnDieToPool(GameObject die, Vector3 baseScale)
    {
        if (die == null)
        {
            return;
        }

        Rigidbody body = die.GetComponent<Rigidbody>();
        if (body != null)
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            body.useGravity = false;
            body.isKinematic = true;
        }

        die.transform.localScale = baseScale;
        die.SetActive(false);
        dicePool.Push(die);
    }

    private void ReturnAllDiceToPool()
    {
        for (int i = activeDice.Count - 1; i >= 0; i--)
        {
            ActiveDie die = activeDice[i];
            ReturnDieToPool(die.Object, die.BaseScale);
        }

        activeDice.Clear();
    }

    private void SendTotalToControllers(int total)
    {
        if (platformController != null)
        {
            platformController.SetMoveCount(total);
        }
        else
        {
            Debug.LogError("Assign platformInstaintiate to ThrowDice.", this);
        }

        if (hatController != null)
        {
            hatController.SetPlatformController(platformController);
            hatController.SetJumpCount(total);
        }
        else
        {
            Debug.LogError("Assign HatJumping to ThrowDice.", this);
        }
    }

    private void EnsureThrowBox()
    {
        if (boundariesCreated)
        {
            return;
        }

        if (throwAreaGizmoCenter == null)
        {
            Debug.LogWarning("Assign an empty Transform to Throw Area Gizmo Center. The ThrowDice transform is used as a fallback.", this);
        }

        if (throwAreaCenter == null)
        {
            Debug.LogWarning("Assign Throw Area Center as the landing destination. A point ahead of Throw Start is used as a fallback.", this);
        }

        Vector3 center = GetBoxCenter();
        Vector3 up = Vector3.up;
        Vector3 right = GetAreaRight();
        Vector3 forward = GetAreaForward();
        Quaternion rotation = Quaternion.LookRotation(forward, up);
        float side = GetPositiveAreaSideLength();
        float height = Mathf.Max(0.1f, throwAreaHeight);
        float thickness = Mathf.Max(0.01f, boundaryThickness);
        float halfSide = side * 0.5f;
        float wallOffset = halfSide + thickness * 0.5f;
        float wallCenterY = height * 0.5f;

        CreateBoundary(groundTag, center - up * (thickness * 0.5f), rotation,
            new Vector3(side + thickness * 2f, thickness, side + thickness * 2f));
        CreateBoundary(groundTag, center + up * wallCenterY - right * wallOffset, rotation,
            new Vector3(thickness, height, side));
        CreateBoundary(groundTag, center + up * wallCenterY + right * wallOffset, rotation,
            new Vector3(thickness, height, side));
        CreateBoundary(groundTag, center + up * wallCenterY - forward * wallOffset, rotation,
            new Vector3(side, height, thickness));
        CreateBoundary(groundTag, center + up * wallCenterY + forward * wallOffset, rotation,
            new Vector3(side, height, thickness));
        CreateBoundary(groundTag, center + up * (height + thickness * 0.5f), rotation,
            new Vector3(side + thickness * 2f, thickness, side + thickness * 2f));

        boundariesCreated = true;
    }

    private void CreateBoundary(string objectName, Vector3 position, Quaternion rotation, Vector3 size)
    {
        GameObject boundary = new GameObject(string.IsNullOrEmpty(objectName) ? "DiceBoundary" : objectName);
        boundary.transform.position = position;
        boundary.transform.rotation = rotation;
        BoxCollider box = boundary.AddComponent<BoxCollider>();
        box.size = size;
        box.sharedMaterial = dicePhysicsMaterial;
        boundaryObjects.Add(boundary);
    }

    private void ApplyPhysicsMaterial(GameObject instance)
    {
        if (dicePhysicsMaterial == null)
        {
            return;
        }

        Collider[] colliders = instance.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].sharedMaterial = dicePhysicsMaterial;
        }
    }

    private void SetupCollisionSound(GameObject instance)
    {
        DiceCollisionSound sound = instance.GetComponent<DiceCollisionSound>();
        if (sound == null)
        {
            sound = instance.AddComponent<DiceCollisionSound>();
        }

        sound.Configure(groundTag, diceTag);
    }

    private static Quaternion GetRotationForFace(Quaternion currentRotation, int face)
    {
        Vector3 localFaceNormal = GetLocalNormalForFace(face);
        Vector3 worldFaceNormal = currentRotation * localFaceNormal;
        return Quaternion.FromToRotation(worldFaceNormal, Vector3.up) * currentRotation;
    }

    private static int GetTopFace(Quaternion rotation)
    {
        int topFace = 1;
        float bestDot = -Mathf.Infinity;
        for (int face = 1; face <= 6; face++)
        {
            float dot = Vector3.Dot(rotation * GetLocalNormalForFace(face), Vector3.up);
            if (dot > bestDot)
            {
                bestDot = dot;
                topFace = face;
            }
        }

        return topFace;
    }

    private static Vector3 GetLocalNormalForFace(int face)
    {
        // Die local axes: up=1, right=2, forward=3, back=4, left=5, down=6.
        switch (face)
        {
            case 1: return Vector3.up;
            case 2: return Vector3.right;
            case 3: return Vector3.forward;
            case 4: return Vector3.back;
            case 5: return Vector3.left;
            case 6: return Vector3.down;
            default: return Vector3.up;
        }
    }

    private Vector3 GetDieBoundsExtents(GameObject die)
    {
        Collider[] colliders = die.GetComponentsInChildren<Collider>();
        if (colliders.Length == 0)
        {
            return Vector3.one * 0.165f;
        }

        Bounds bounds = colliders[0].bounds;
        for (int i = 1; i < colliders.Length; i++)
        {
            bounds.Encapsulate(colliders[i].bounds);
        }

        return new Vector3(
            Mathf.Max(0.01f, bounds.extents.x),
            Mathf.Max(0.01f, bounds.extents.y),
            Mathf.Max(0.01f, bounds.extents.z));
    }

    private Vector3 ClampToThrowBox(Vector3 position, Vector3 dieExtents)
    {
        Vector3 center = GetBoxCenter();
        Vector3 right = GetAreaRight();
        Vector3 forward = GetAreaForward();
        Vector3 offset = position - center;
        float margin = Mathf.Max(0.02f, boundaryThickness * 0.5f);
        float halfSide = GetPositiveAreaSideLength() * 0.5f;
        float maxX = Mathf.Max(0f, halfSide - dieExtents.x - margin);
        float maxZ = Mathf.Max(0f, halfSide - dieExtents.z - margin);
        float minY = dieExtents.y + margin;
        float maxY = Mathf.Max(minY, throwAreaHeight - dieExtents.y - margin);

        float x = Mathf.Clamp(Vector3.Dot(offset, right), -maxX, maxX);
        float z = Mathf.Clamp(Vector3.Dot(offset, forward), -maxZ, maxZ);
        float y = Mathf.Clamp(Vector3.Dot(offset, Vector3.up), minY, maxY);
        return center + right * x + Vector3.up * y + forward * z;
    }

    private Vector3 GetStartPosition()
    {
        return throwStartPoint != null ? throwStartPoint.position : transform.position;
    }

    private Vector3 GetBoxCenter()
    {
        return throwAreaGizmoCenter != null ? throwAreaGizmoCenter.position : transform.position;
    }

    private Vector3 GetLandingCenter()
    {
        if (throwAreaCenter != null)
        {
            return throwAreaCenter.position;
        }

        Transform reference = directionReference != null ? directionReference : transform;
        Vector3 localDirection = localThrowDirection.sqrMagnitude > 0f
            ? localThrowDirection.normalized
            : Vector3.forward;
        return GetStartPosition() + reference.TransformDirection(localDirection) * throwDistance;
    }

    private Vector3 GetAreaForward()
    {
        Transform frame = directionReference != null ? directionReference : transform;
        Vector3 forward = Vector3.ProjectOnPlane(frame.forward, Vector3.up);
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    private Vector3 GetAreaRight()
    {
        return Vector3.Cross(Vector3.up, GetAreaForward()).normalized;
    }

    private Vector3 GetRandomStartOffset()
    {
        return GetAreaRight() * UnityEngine.Random.Range(-0.12f, 0.12f) +
               GetAreaForward() * UnityEngine.Random.Range(-0.12f, 0.12f);
    }

    private float GetPositiveAreaSideLength()
    {
        return Mathf.Max(0.1f, Mathf.Abs(throwAreaSideLength));
    }

    private void OnDrawGizmos()
    {
        Vector3 floorCenter = GetBoxCenter();
        Vector3 start = ClampToThrowBox(GetStartPosition(), Vector3.one * 0.18f);
        Vector3 landingCenter = ClampToThrowBox(GetLandingCenter(), Vector3.one * 0.18f);
        Vector3 forward = GetAreaForward();
        Quaternion boxRotation = Quaternion.LookRotation(forward, Vector3.up);
        float side = GetPositiveAreaSideLength();
        float height = Mathf.Max(0.1f, throwAreaHeight);
        float thickness = Mathf.Max(0.01f, boundaryThickness);

        Gizmos.color = new Color(0.2f, 0.9f, 1f, 1f);
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(floorCenter + Vector3.up * (height * 0.5f), boxRotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(side + thickness * 2f, height + thickness * 2f, side + thickness * 2f));
        Gizmos.matrix = previousMatrix;

        DrawSquare(floorCenter, GetAreaRight(), forward, side);
        Gizmos.DrawWireSphere(start, 0.11f);

        if (drawThrowArc)
        {
            Vector3 target = landingCenter + Vector3.up * 0.18f;
            Vector3 velocity = CalculateLaunchVelocity(start, target, throwDuration);
            Vector3 previous = start;
            const int segments = 32;
            float duration = Mathf.Max(0.1f, throwDuration);
            for (int i = 1; i <= segments; i++)
            {
                float time = duration * i / segments;
                Vector3 point = start + velocity * time + 0.5f * Physics.gravity * time * time;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
        else
        {
            Gizmos.DrawLine(start, landingCenter);
        }

        Gizmos.DrawWireSphere(floorCenter, 0.08f);
        Gizmos.DrawWireSphere(landingCenter, 0.11f);

#if UNITY_EDITOR
        Handles.color = Gizmos.color;
        Handles.Label(start + Vector3.up * 0.16f, "Throw start");
        Handles.Label(floorCenter + Vector3.up * 0.16f, "Gizmo box floor");
        Handles.Label(landingCenter + Vector3.up * 0.16f, "Throw end");
#endif
    }

    private static void DrawSquare(Vector3 center, Vector3 right, Vector3 forward, float sideLength)
    {
        right = right.sqrMagnitude > 0f ? right.normalized : Vector3.right;
        forward = forward.sqrMagnitude > 0f ? forward.normalized : Vector3.forward;
        Vector3 halfRight = right * (sideLength * 0.5f);
        Vector3 halfForward = forward * (sideLength * 0.5f);

        Vector3 corner0 = center - halfRight - halfForward;
        Vector3 corner1 = center + halfRight - halfForward;
        Vector3 corner2 = center + halfRight + halfForward;
        Vector3 corner3 = center - halfRight + halfForward;
        Gizmos.DrawLine(corner0, corner1);
        Gizmos.DrawLine(corner1, corner2);
        Gizmos.DrawLine(corner2, corner3);
        Gizmos.DrawLine(corner3, corner0);
    }

    private static void DestroyObjects(List<GameObject> objects)
    {
        for (int i = 0; i < objects.Count; i++)
        {
            if (objects[i] != null)
            {
                Destroy(objects[i]);
            }
        }

        objects.Clear();
    }
}
