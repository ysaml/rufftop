using System.Collections.Generic;
using UnityEngine;

public class BladeManager : MonoBehaviour
{
    [SerializeField] List<BeyMovement> blades;

    [SerializeField] List<Transform> bladePositions = new();


    public void StartSpin()
    {
        foreach (var blade in blades)
        {
            if (blade.isActiveAndEnabled)
            {
                blade.ResetBlade();
                blade.transform.SetPositionAndRotation(bladePositions[blades.IndexOf(blade)].position, Quaternion.identity);
                blade.StartSpinGradual(3f);
            }
        }
    }

    public void StartFall()
    {
        foreach (var blade in blades)
        {
            if (blade.isActiveAndEnabled)
            {
                blade.ActivateGravity();
            }
        }
    }

    public BeyMovement GetBlade(int index)
    {
        if (index >= 0 && index < blades.Count)
        {
            return blades[index];
        }
        return null;
    }

    public void BreakAllBlades()
    {
        foreach (var blade in blades)
        {
            if (blade.isActiveAndEnabled)
            {
                blade.BreakRandomComponent();
            }
        }
    }
}
