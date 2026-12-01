using System;
using TMPro;
using UnityEngine;

public class Playerprefs_data : MonoBehaviour
{
    private const string SaveKey = "BoardGame.PlatformRow.v1";
    private const string FruitCountPrefix = "BoardGame.FruitCount.v1.";
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private ParticleSystem landingParticles;

    public int Number { get; private set; }

    public static int LoadFruitCount(string fruitId)
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(FruitCountPrefix + fruitId, 0));
    }

    public static int AddFruit(string fruitId)
    {
        int total = LoadFruitCount(fruitId);
        if (total < int.MaxValue)
            total++;
        PlayerPrefs.SetInt(FruitCountPrefix + fruitId, total);
        PlayerPrefs.Save();
        return total;
    }

    public void Initialize(GameObject platformRoot, Color platformColor)
    {
        // A reference to another instance or the prefab asset would overwrite the same label.
        if (numberText == null || !numberText.transform.IsChildOf(platformRoot.transform))
        {
            numberText = GetComponent<TMP_Text>();
            if (numberText == null)
                numberText = platformRoot.GetComponentInChildren<TMP_Text>();
            if (numberText == null)
                numberText = platformRoot.GetComponentInChildren<TMP_Text>(true);
        }
        if (numberText == null)
            Debug.LogWarning("No TMP number label found on this platform. Assign Number Text on the prefab.", platformRoot);

        if (landingParticles == null || !landingParticles.transform.IsChildOf(platformRoot.transform))
            landingParticles = platformRoot.GetComponentInChildren<ParticleSystem>(true);
        if (landingParticles == null)
            return;

        foreach (ParticleSystem system in landingParticles.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = system.main;
            main.startColor = platformColor;
            main.playOnAwake = false;
            main.loop = false;
            main.stopAction = ParticleSystemStopAction.None;
        }
        landingParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void SetNumber(int number)
    {
        Number = number;
        if (numberText == null)
            return;

        string label = number.ToString();
        if (numberText.text != label)
        {
            numberText.text = label;
            numberText.ForceMeshUpdate();
        }
    }

    public void PlayLandingParticles()
    {
        if (landingParticles == null)
            return;

        landingParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        landingParticles.Play(true);
    }

    [Serializable]
    public class SavedRow
    {
        public int count;
        public int firstNumber;
        public int[] typeIndices;
    }

    public static void SaveRow(int firstNumber, int[] typeIndices)
    {
        var row = new SavedRow { firstNumber = firstNumber, count = typeIndices.Length, typeIndices = typeIndices };
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(row));
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Platform/Delete Platform Save")]
#endif
    public static void DeleteData()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        Debug.Log("Platform save cleared. The next new run starts at platform 0.");
    }

    public static SavedRow LoadRow(int openingCount, int capacity, int typeCount)
    {
        if (!PlayerPrefs.HasKey(SaveKey))
            return null;

        SavedRow row;
        try
        {
            row = JsonUtility.FromJson<SavedRow>(PlayerPrefs.GetString(SaveKey));
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (row == null || row.count < openingCount || row.count > capacity ||
            row.firstNumber < 0 || (row.count < capacity && row.firstNumber != 0) ||
            row.firstNumber > int.MaxValue - row.count ||
            row.typeIndices == null || row.typeIndices.Length != row.count)
            return null;

        foreach (int index in row.typeIndices)
        {
            if (index < 0 || index >= typeCount)
                return null;
        }
        return row;
    }
}
