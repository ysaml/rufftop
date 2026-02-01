using UnityEngine;

public class ChanceToShow : MonoBehaviour
{
    [SerializeField] private GameObject[] objectsToShow;
    [SerializeField] private float showDuration = 1f;
    [SerializeField] private float chanceToShow = 1f;
    [SerializeField] private float interval = 10f;

    private float[] hideTimers;
    private float nextShowTime = 0f;
    private bool[] isActive;

    void OnEnable()
    {
        if (objectsToShow == null || objectsToShow.Length == 0)
            return;

        hideTimers = new float[objectsToShow.Length];
        isActive = new bool[objectsToShow.Length];
        nextShowTime = Time.time + interval;
    }

    void Update()
    {
        if (objectsToShow == null || objectsToShow.Length == 0)
            return;

        // Check if it's time to show objects
        if (Time.time >= nextShowTime && Random.value <= chanceToShow)
        {
            for (int i = 0; i < objectsToShow.Length; i++)
            {
                GameObject obj = objectsToShow[i];
                if (obj != null)
                {
                    obj.SetActive(true);
                    hideTimers[i] = Time.time + showDuration;
                    isActive[i] = true;
                }
            }
            nextShowTime = Time.time + interval;
        }

        // Hide objects when their timer expires
        for (int i = 0; i < objectsToShow.Length; i++)
        {
            if (isActive[i] && Time.time >= hideTimers[i])
            {
                GameObject obj = objectsToShow[i];
                if (obj != null)
                {
                    obj.SetActive(false);
                    isActive[i] = false;
                }
            }
        }
    }
}
