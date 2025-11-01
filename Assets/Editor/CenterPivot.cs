using UnityEngine;
using UnityEditor;

public class CenterPivotTool
{
    [MenuItem("Tools/Center Parent Pivot (Recursive)")]
    static void CenterParentPivot()
    {
        if (Selection.activeTransform == null)
        {
            Debug.LogError("Select a parent object in Hierarchy!");
            return;
        }
        Transform parent = Selection.activeTransform;

        // Gather all child renderers recursively
        Renderer[] renderers = parent.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Debug.LogError("No renderers found!");
            return;
        }

        // Compute center point
        Vector3 center = Vector3.zero;
        foreach (Renderer r in renderers)
            center += r.transform.position;
        center /= renderers.Length;

        // Move parent to center
        Vector3 offset = center - parent.position;
        parent.position = center;

        // Move all children to preserve world position
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child == parent) continue;
            child.position -= offset;
        }

        Debug.Log("Pivot centered for parent: " + parent.name);
    }
}