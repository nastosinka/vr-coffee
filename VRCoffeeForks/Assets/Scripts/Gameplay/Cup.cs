using UnityEngine;

public class Cup : MonoBehaviour
{
    [SerializeField] private bool isFilled;
    [SerializeField] private string coffeeBase;
    [SerializeField] private string syrup;
    [SerializeField] private string topping;

    public bool IsFilled => isFilled;
    public string CoffeeBase => coffeeBase;
    public string Syrup => syrup;
    public string Topping => topping;

    public void Fill(string coffee, string syrup, string topping)
    {
        if (isFilled)
            return;

        coffeeBase = coffee;
        this.syrup = syrup;
        this.topping = topping;
        isFilled = true;

        Debug.Log(
            "Cup filled: " + coffeeBase +
            ", " + syrup +
            ", " + topping
        );
    }

    public void Clear()
    {
        isFilled = false;
        coffeeBase = "";
        syrup = "";
        topping = "";
    }
}