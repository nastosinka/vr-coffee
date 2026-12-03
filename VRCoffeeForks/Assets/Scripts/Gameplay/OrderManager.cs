using UnityEngine;
using VRCoffee.UI;

public class OrderManager : MonoBehaviour
{
    public CoffeeRecipe CurrentOrder { get; private set; }

    private void Start()
    {
        GenerateOrder();
    }

    public void GenerateOrder()
    {
        GameplayHud hud = GameplayHud.Instance;

        if (hud == null)
        {
            Debug.LogError("OrderManager: GameplayHud not found");
            return;
        }

        if (hud.recipes == null || hud.recipes.Length == 0)
        {
            Debug.LogError("OrderManager: recipe list is empty");
            return;
        }

        int index = Random.Range(0, hud.recipes.Length);

        CurrentOrder = hud.recipes[index];

        hud.SetOrder(CurrentOrder.title, null);

        Debug.Log(
            "New order: " + CurrentOrder.title +
            "\nButton: " + CurrentOrder.button +
            "\nSyrup: " + CurrentOrder.syrup +
            "\nTopping: " + CurrentOrder.topping
        );
    }
}