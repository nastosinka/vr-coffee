using UnityEngine;

public class Cup : MonoBehaviour
{
    [SerializeField] private bool isFilled;
    [SerializeField] private string coffeeBase;
    [SerializeField] private string syrup;
    [SerializeField] private string topping;

    [Header("Visual materials")]
    [SerializeField] private Material[] coffeeMaterials;
    [SerializeField] private Material[] syrupMaterials;
    [SerializeField] private Material[] toppingMaterials;

    public bool IsFilled => isFilled;
    public string CoffeeBase => coffeeBase;
    public string Syrup => syrup;
    public string Topping => topping;

    private void Awake()
    {
        UpdateVisuals();
    }

    public void Fill(string coffee, string syrup, string topping)
    {
        if (isFilled)
            return;

        coffeeBase = coffee;
        this.syrup = syrup;
        this.topping = topping;
        isFilled = true;

        UpdateVisuals();

        Debug.Log(
            "Cup filled: " + coffeeBase +
            ", " + syrup +
            ", " + topping
        );
    }

    public void AddSyrup(string ingredient)
    {
        if (!isFilled || Time.timeScale == 0f)
            return;

        if (!string.IsNullOrEmpty(syrup) &&
            syrup != "Не используется")
            return;

        syrup = ingredient;
        UpdateVisuals();

        Debug.Log("Syrup added: " + syrup);
    }

    public void AddTopping(string ingredient)
    {
        if (!isFilled || Time.timeScale == 0f)
            return;

        if (!string.IsNullOrEmpty(topping) &&
            topping != "Не используется")
            return;

        topping = ingredient;
        UpdateVisuals();

        Debug.Log("Topping added: " + topping);
    }
    public void Clear()
    {
        isFilled = false;
        coffeeBase = "";
        syrup = "";
        topping = "";

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        SetLayer(
            "Cup_Liquid",
            isFilled ? GetCoffeeMaterial() : null,
            0
        );

        SetLayer(
            "Cup_Syrup",
            isFilled ? GetSyrupMaterial() : null,
            1
        );

        SetLayer(
            "Cup_Topping",
            isFilled ? GetToppingMaterial() : null,
            2
        );
    }

    private void SetLayer(
        string layerName, Material material, int sortingOrder)
    {
        Transform layer = transform.Find(layerName);

        if (layer == null)
            return;

        MeshRenderer meshRenderer =
            layer.GetComponent<MeshRenderer>();

        if (meshRenderer != null && material != null)
        {
            meshRenderer.sharedMaterial = material;
            meshRenderer.sortingOrder = sortingOrder;
        }

        layer.gameObject.SetActive(material != null);
    }

    private Material GetCoffeeMaterial()
    {
        int index = coffeeBase switch
        {
            "Жёлтая (латте)" => 0,
            "Коричневая (капучино)" => 1,
            "Розовая (раф)" => 2,
            "Синяя (американо)" => 3,
            "Чёрная (эспрессо)" => 4,
            "Красная (эспрессо)" => 4,
            "Флэт уайт" => 5,
            _ => -1
        };

        return GetMaterial(coffeeMaterials, index);
    }

    private Material GetSyrupMaterial()
    {
        int index = syrup switch
        {
            "Мята" => 0,
            "Яблоко" => 1,
            "Лаванда" => 2,
            _ => -1
        };

        return GetMaterial(syrupMaterials, index);
    }

    private Material GetToppingMaterial()
    {
        int index = topping switch
        {
            "Блёстки" => 0,
            "Полевые цветы" => 1,
            "Кокосовая стружка" => 2,
            "Корица" => 3,
            _ => -1
        };

        return GetMaterial(toppingMaterials, index);
    }

    private Material GetMaterial(Material[] materials, int index)
    {
        if (materials == null ||
            index < 0 ||
            index >= materials.Length)
            return null;

        return materials[index];
    }

#if UNITY_EDITOR

    [ContextMenu("Setup Cup Materials")]
    private void SetupCupMaterials()
    {
        UnityEditor.Undo.RecordObject(this, "Setup Cup Materials");

        coffeeMaterials = new Material[]
        {
            LoadMaterial("drinks/Coffee_Latte.mat"),
            LoadMaterial("drinks/Coffee_Cappuccino.mat"),
            LoadMaterial("drinks/Coffee_Raf.mat"),
            LoadMaterial("drinks/Coffee_Americano.mat"),
            LoadMaterial("drinks/Coffee_Espresso.mat"),
            LoadMaterial("drinks/Coffee_FlatWhite.mat")
        };

        syrupMaterials = new Material[]
        {
            LoadMaterial("syrups/syrup_mint.mat"),
            LoadMaterial("syrups/syrup_apple.mat"),
            LoadMaterial("syrups/syrup_lavender.mat")
        };

        toppingMaterials = new Material[]
        {
            LoadMaterial("toppings/topping_gliter.mat"),
            LoadMaterial("toppings/topping_flower.mat"),
            LoadMaterial("toppings/topping_coconut.mat"),
            LoadMaterial("toppings/topping_cinnamon.mat")
        };

        UnityEditor.EditorUtility.SetDirty(this);

        Debug.Log("Cup materials configured!");
    }

    private Material LoadMaterial(string path)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/materials/" + path
        );
    }

#endif
}