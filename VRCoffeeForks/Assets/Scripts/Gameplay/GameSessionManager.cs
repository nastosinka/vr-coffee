using UnityEngine;
using UnityEngine.SceneManagement;
using VRCoffee.UI;

public class GameSessionManager : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float shiftDuration = 10f;
    [SerializeField] private OrderManager orderManager;

    private float remainingTime;
    private bool shiftEnded;

    private void Start()
    {
        Time.timeScale = 1f;
        remainingTime = shiftDuration;
        shiftEnded = false;

        ShiftScreenController.SetResults(0, 0, 0);
        UpdateTimerUI();
    }

    private void Update()
    {
        if (shiftEnded)
            return;

        remainingTime = Mathf.Max(
            0f, remainingTime - Time.deltaTime
        );

        UpdateTimerUI();

        if (remainingTime <= 0f)
        {
            EndShift();
        }
    }

    private void UpdateTimerUI()
    {
        if (GameplayHud.Instance != null)
        {
            GameplayHud.Instance.SetRemainingTime(
                remainingTime
            );
        }
    }

    private void EndShift()
    {
        if (shiftEnded)
            return;

        shiftEnded = true;

        if (orderManager != null)
        {
            ShiftScreenController.SetResults(
                orderManager.Coins,
                orderManager.CompletedOrders,
                orderManager.Mistakes
            );
        }
        else
        {
            ShiftScreenController.SetResults(0, 0, 0);
        }

        SceneManager.LoadScene(
            ShiftScreenController.ResultsScene
        );
    }
}