using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class OrderDelivery : MonoBehaviour
{
    [SerializeField] private OrderManager orderManager;

    public void Deliver(SelectEnterEventArgs args)
    {
        if (Time.timeScale == 0f)
            return;

        if (orderManager == null)
        {
            Debug.LogError("OrderDelivery: OrderManager missing");
            return;
        }

        Cup cup = args.interactableObject.transform
            .GetComponentInParent<Cup>();

        if (cup == null)
            return;

        if (!cup.IsFilled)
        {
            Debug.Log("Cannot deliver an empty cup");
            return;
        }

        CupReset cupReset = cup.GetComponent<CupReset>();

        if (cupReset == null)
        {
            Debug.LogError("CupReset component missing");
            return;
        }

        if (orderManager.CompleteOrder(cup))
        {
            cupReset.ReturnToStart();
        }
    }
}