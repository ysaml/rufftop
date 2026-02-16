using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class MeshCombiner : MonoBehaviour
{
    private Mesh combinedMesh;

    void Start()
    {
        CombineAllMeshes();
    }

    public void CombineAllMeshes()
    {
        // Collect all mesh filters in children, ignoring the parent's own (if any)
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        List<CombineInstance> combineInstances = new List<CombineInstance>();

        foreach (var meshFilter in meshFilters)
        {
            // Skip the parent and null meshes
            if (meshFilter.gameObject == this.gameObject) continue;
            if (meshFilter.sharedMesh == null) continue;

            CombineInstance combine = new CombineInstance();
            combine.mesh = meshFilter.sharedMesh;
            combine.transform = meshFilter.transform.localToWorldMatrix;
            combineInstances.Add(combine);

            // Disable the original child renderers and colliders
            DisableRendererAndCollider(meshFilter);
        }

        // If no valid meshes to combine, log warning and return
        if (combineInstances.Count == 0)
        {
            Debug.LogWarning("No child meshes found to combine.", this);
            return;
        }

        // Create the new combined mesh
        combinedMesh = new Mesh();
        combinedMesh.name = "CombinedMesh";
        combinedMesh.CombineMeshes(combineInstances.ToArray(), true, true);
        combinedMesh.RecalculateBounds();

        // Assign the combined mesh to the parent's MeshFilter
        MeshFilter parentMeshFilter = GetComponent<MeshFilter>();
        if (parentMeshFilter != null)
        {
            parentMeshFilter.mesh = combinedMesh;
        }
        else
        {
            Debug.LogError("MeshFilter component missing on parent.", this);
        }

        // Assign the same mesh to the parent's MeshCollider
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider != null)
        {
            meshCollider.convex = false;
            meshCollider.sharedMesh = null; // Reset before assigning
            meshCollider.sharedMesh = combinedMesh;
        }
        else
        {
            Debug.LogError("MeshCollider component missing on parent.", this);
        }

        Debug.Log($"Successfully combined {combineInstances.Count} meshes.", this);
    }

    private void DisableRendererAndCollider(MeshFilter meshFilter)
    {
        Renderer renderer = meshFilter.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.enabled = false;
        }

        Collider collider = meshFilter.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
        }
    }
}
