using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Creates the number of input fields selected by the dropdown, keeps each
/// non-empty value in the range 1..6, and publishes the current sum/frequencies.
/// </summary>
public class DropdownInputSpawner : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown dropdown;
    [SerializeField] private TMP_InputField inputFieldPrefab;
    [SerializeField] private Transform inputContainer;
    [SerializeField] private TMP_Text sumText;
    [SerializeField] private TMP_Text countsText;
    [SerializeField] private TextRecording testRecording;
    [SerializeField] private Button startButton;
    [SerializeField] private ThrowDice throwDice;
    [SerializeField] private UnityEvent<int> onCountReady = new UnityEvent<int>();

    private readonly List<TMP_InputField> spawnedFields = new List<TMP_InputField>();
    private readonly Dictionary<TMP_InputField, UnityAction<string>> inputListeners =
        new Dictionary<TMP_InputField, UnityAction<string>>();
    private readonly int[] valueCounts = new int[6];
    private bool isProcessing;

    public int CurrentSum { get; private set; }

    /// <summary>Invoked with the sum and a six-element count array (indices 0..5 mean faces 1..6).</summary>
    public event Action<int, int[]> StatsChanged;

    private void Start()
    {
        if (dropdown == null || inputFieldPrefab == null || inputContainer == null)
        {
            Debug.LogError("Assign the dropdown, input field prefab, and input container.", this);
            enabled = false;
            return;
        }

        dropdown.onValueChanged.AddListener(OnDropdownChanged);
        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartClicked);
        }
        else
        {
            Debug.LogError("Assign the Start button in the Inspector.", this);
        }

        if (throwDice == null)
        {
            Debug.LogError("Assign ThrowDice in the Inspector.", this);
        }

        if (testRecording == null)
        {
            testRecording = GetComponentInChildren<TextRecording>(true);
        }

        if (testRecording == null)
        {
            testRecording = inputContainer.GetComponentInChildren<TextRecording>(true);
        }

        if (testRecording == null)
        {
            Debug.LogWarning("Assign the Test TextRecording or place it under the input container.", this);
        }
        else if (throwDice != null)
        {
            throwDice.SetTextRecording(testRecording);
        }

        OnDropdownChanged(dropdown.value);
        UpdateStartButton();
    }

    private void OnDestroy()
    {
        if (dropdown != null)
        {
            dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
        }

        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartClicked);
        }

        if (throwDice != null)
        {
            throwDice.RollFinished -= OnRollFinished;
        }

        for (int i = 0; i < spawnedFields.Count; i++)
        {
            if (spawnedFields[i] != null)
            {
                RemoveInputListener(spawnedFields[i]);
            }
        }
    }

    /// <summary>Returns a copy so callers cannot alter the spawner's live statistics.</summary>
    public int[] GetValueCounts()
    {
        return (int[])valueCounts.Clone();
    }

    private void OnDropdownChanged(int selectedIndex)
    {
        if (isProcessing)
        {
            return;
        }

        int fieldCount = selectedIndex + 1;

        if (selectedIndex >= 0 &&
            selectedIndex < dropdown.options.Count &&
            int.TryParse(dropdown.options[selectedIndex].text, out int optionNumber))
        {
            fieldCount = optionNumber;
        }

        // Keep the existing dropdown behavior: it controls how many fields exist.
        fieldCount = Mathf.Clamp(fieldCount, 1, 9);

        for (int i = spawnedFields.Count - 1; i >= 0; i--)
        {
            TMP_InputField field = spawnedFields[i];
            if (field != null)
            {
                RemoveInputListener(field);
                field.gameObject.SetActive(false);
                Destroy(field.gameObject);
            }
        }
        spawnedFields.Clear();

        for (int i = 0; i < fieldCount; i++)
        {
            TMP_InputField field = Instantiate(inputFieldPrefab, inputContainer, false);
            ConfigureInputField(field);
            spawnedFields.Add(field);
        }

        PositionTestRecording();
        RecalculateAndNotify();
        UpdateStartButton();
    }

    private void ConfigureInputField(TMP_InputField field)
    {
        field.contentType = TMP_InputField.ContentType.IntegerNumber;
        field.characterValidation = TMP_InputField.CharacterValidation.Integer;
        field.characterLimit = 1;
        field.SetTextWithoutNotify(string.Empty);
        UnityAction<string> listener = text => OnInputChanged(field, text);
        inputListeners[field] = listener;
        field.onValueChanged.AddListener(listener);
    }

    private void PositionTestRecording()
    {
        RectTransform containerRect = inputContainer as RectTransform;
        if (testRecording == null || containerRect == null)
        {
            return;
        }

        GridLayoutGroup grid = inputContainer.GetComponent<GridLayoutGroup>();
        if (grid != null)
        {
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
        }

        testRecording.PlaceBelowInputs(containerRect, spawnedFields, grid, 3);
    }

    private void RemoveInputListener(TMP_InputField field)
    {
        if (inputListeners.TryGetValue(field, out UnityAction<string> listener))
        {
            field.onValueChanged.RemoveListener(listener);
            inputListeners.Remove(field);
        }
    }

    private void OnInputChanged(TMP_InputField field, string newText)
    {
        if (field != null && !string.IsNullOrEmpty(newText))
        {
            if (int.TryParse(newText, out int typedValue))
            {
                string validText = Mathf.Clamp(typedValue, 1, 6).ToString();
                if (newText != validText)
                {
                    field.SetTextWithoutNotify(validText);
                }
            }
            else
            {
                field.SetTextWithoutNotify(string.Empty);
            }
        }

        RecalculateAndNotify();
        UpdateStartButton();
    }

    private void RecalculateAndNotify()
    {
        Array.Clear(valueCounts, 0, valueCounts.Length);
        int sum = 0;

        for (int i = 0; i < spawnedFields.Count; i++)
        {
            TMP_InputField field = spawnedFields[i];
            if (field != null && int.TryParse(field.text, out int value) && value >= 1 && value <= 6)
            {
                valueCounts[value - 1]++;
                sum += value;
            }
        }

        CurrentSum = sum;
        if (sumText != null)
        {
            sumText.text = "总和：" + CurrentSum;
        }

        if (countsText != null)
        {
            StringBuilder text = new StringBuilder("种类：");
            for (int face = 1; face <= 6; face++)
            {
                if (face > 1)
                {
                    text.Append("  ");
                }
                text.Append(face).Append("：").Append(valueCounts[face - 1]);
            }
            countsText.text = text.ToString();
        }

        StatsChanged?.Invoke(CurrentSum, GetValueCounts());
    }

    private void OnStartClicked()
    {
        if (isProcessing || throwDice == null || !TryGetEnteredValues(out int[] values))
        {
            UpdateStartButton();
            return;
        }

        throwDice.RollFinished -= OnRollFinished;
        throwDice.RollFinished += OnRollFinished;
        isProcessing = true;
        SetInputsInteractable(false);
        UpdateStartButton();
        throwDice.RollDice(values);
    }

    private bool TryGetEnteredValues(out int[] values)
    {
        values = new int[spawnedFields.Count];
        if (values.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < spawnedFields.Count; i++)
        {
            TMP_InputField field = spawnedFields[i];
            if (field == null || !int.TryParse(field.text, out int value) || value < 1 || value > 6)
            {
                values = null;
                return false;
            }

            values[i] = value;
        }

        return true;
    }

    private void OnRollFinished(bool succeeded, int total)
    {
        if (succeeded)
        {
            if (onCountReady != null)
            {
                onCountReady.Invoke(total);
            }
        }

        isProcessing = false;
        SetInputsInteractable(true);
        UpdateStartButton();
    }

    private void SetInputsInteractable(bool interactable)
    {
        if (dropdown != null)
        {
            dropdown.interactable = interactable;
        }

        for (int i = 0; i < spawnedFields.Count; i++)
        {
            if (spawnedFields[i] != null)
            {
                spawnedFields[i].interactable = interactable;
            }
        }
    }

    private void UpdateStartButton()
    {
        if (startButton != null)
        {
            startButton.interactable = !isProcessing && throwDice != null && TryGetEnteredValues(out _);
        }
    }
}
