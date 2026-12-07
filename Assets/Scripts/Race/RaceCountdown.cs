using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class RaceCountdown : MonoBehaviour
{
    [SerializeField] private int countdownSeconds = 3;
    [SerializeField] private UnityEvent<int> onCountChanged;
    [SerializeField] private UnityEvent onRaceStarted;

    public bool IsRacing { get; private set; }

    public void Begin()
    {
        if (!gameObject.activeInHierarchy) return;
        StopAllCoroutines();
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        IsRacing = false;
        for (int value = Mathf.Max(1, countdownSeconds); value > 0; value--)
        {
            onCountChanged?.Invoke(value);
            yield return new WaitForSeconds(1f);
        }

        onCountChanged?.Invoke(0);
        IsRacing = true;
        onRaceStarted?.Invoke();
    }
}
