using UnityEngine;

public class Bob : MonoBehaviour
{
    private Vector3 startPos;

    void Awake()
    {
        startPos = transform.localPosition;
    }

    void Update()
    {
        float offset = Mathf.Sin(Time.time * 4f) * 0.1f;
        transform.localPosition = startPos + Vector3.up * offset;
    }
}