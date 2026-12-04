using UnityEngine;
using VRCoffee.UI;

public class OrderManager : MonoBehaviour
{
    public CoffeeRecipe CurrentOrder { get; private set; }

    public int Coins { get; private set; }
    public int CompletedOrders { get; private set; }
    public int Mistakes { get; private set; }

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

        Debug.Log("New order: " + CurrentOrder.title);
    }

    public bool CompleteOrder(Cup cup)
    {
        if (Time.timeScale == 0f)
            return false;

        if (cup == null || !cup.IsFilled || CurrentOrder == null)
            return false;

        int errors = 0;

        if (cup.CoffeeBase != CurrentOrder.button)
            errors++;

        if (cup.Syrup != CurrentOrder.syrup)
            errors++;

        if (cup.Topping != CurrentOrder.topping)
            errors++;

        int reward = errors switch
        {
            0 => 10,
            1 => 6,
            2 => 3,
            _ => 0
        };

        Coins += reward;
        CompletedOrders++;
        Mistakes += errors;

        cup.Clear();

        GameplayHud.Instance.SetCoins(Coins);
        GameplayHud.Instance.ShowOrderCompleted();

        Debug.Log(
            "Order completed. Errors: " + errors +
            ". Reward: " + reward +
            ". Total coins: " + Coins
        );

        GenerateOrder();

        return true;
    }
}