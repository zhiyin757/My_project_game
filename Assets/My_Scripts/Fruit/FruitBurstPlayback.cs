using System.Collections.Generic;
using UnityEngine;

// Created on the temporary burst root. Its lifetime is independent of the source fruit.
public class FruitBurstPlayback : MonoBehaviour
{
    internal readonly List<Mesh> BakedMeshes = new List<Mesh>();

    private void OnDestroy()
    {
        foreach (Mesh mesh in BakedMeshes)
            Destroy(mesh);
    }
}
