using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AllplatformData", menuName = "AllplatformData/Alldata")]
public class AllPlatform_Data : ScriptableObject
{
    private static AllPlatform_Data instance;

    /// <summary>
    /// Singleton access point. The asset must be placed in a Resources folder
    /// and named "FruitData" (without the file extension).
    /// </summary>
    public static AllPlatform_Data Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<AllPlatform_Data>("FruitData");
                if (instance == null)
                {
                    throw new InvalidOperationException(
                        "AllPlatform_Data asset was not found. Put the FruitData asset in a Resources folder.");
                }
            }

            return instance;
        }
    }

    [SerializeField] private List<Platform_Type> Alltype = new List<Platform_Type>();
    public int AllTypeCount
    {
        get { return Alltype.Count; }
    }

    /// <summary>Returns the Alltype item at the specified zero-based index.</summary>
    public Platform_Type GetAllType(int index)
    {
        if (index < 0 || index >= Alltype.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Index is outside the Alltype list.");
        }

        return Alltype[index];
    }
}
