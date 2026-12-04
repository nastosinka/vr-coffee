using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class CoffeeMachine : MonoBehaviour
{
    [SerializeField] private XRSocketInteractor cupSocket;
    [SerializeField] private OrderManager orderManager;

    public void Brew(string coffeeBase)
    {
        if (Time.timeScale == 0f)
            return;

        if (cupSocket == null || orderManager == null)
        {
            Debug.LogError("CoffeeMachine: missing references");
            return;
        }

        if (!cupSocket.hasSelection)
        {
            Debug.Log("No cup in coffee machine");
            return;
        }

        var selected = cupSocket.GetOldestInteractableSelected();

        Cup cup = selected.transform.GetComponentInParent<Cup>();

        if (cup == null)
        {
            Debug.Log("Selected object is not a cup");
            return;
        }

        if (cup.IsFilled)
        {
            Debug.Log("Cup is already filled");
            return;
        }

        var order = orderManager.CurrentOrder;

        if (order == null)
        {
            Debug.LogWarning("No active order");
            return;
        }

        // Temporary: syrup and topping are added automatically.
        cup.Fill(coffeeBase, order.syrup, order.topping);

        Debug.Log("Coffee prepared: " + coffeeBase);
    }
}