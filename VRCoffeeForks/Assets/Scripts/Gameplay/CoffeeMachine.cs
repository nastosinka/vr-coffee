using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CoffeeMachine : MonoBehaviour
{
    [SerializeField] private XRSocketInteractor cupSocket;
    [SerializeField] private OrderManager orderManager;

    private Cup GetCurrentCup()
    {
        if (cupSocket == null || !cupSocket.hasSelection)
        {
            Debug.Log("No cup in coffee machine");
            return null;
        }

        var selected = cupSocket.GetOldestInteractableSelected();

        return selected.transform.GetComponentInParent<Cup>();
    }

    public void Brew(string coffeeBase)
    {
        if (Time.timeScale == 0f)
            return;

        Cup cup = GetCurrentCup();

        if (cup == null || cup.IsFilled)
            return;

        if (orderManager == null ||
            orderManager.CurrentOrder == null)
            return;

        cup.Fill(
            coffeeBase,
            "Не используется",
            "Не используется"
        );

        Debug.Log("Coffee prepared: " + coffeeBase);
    }

    public void AddSyrup(string ingredient)
    {
        Cup cup = GetCurrentCup();

        if (cup != null)
            cup.AddSyrup(ingredient);
    }

    public void AddTopping(string ingredient)
    {
        Cup cup = GetCurrentCup();

        if (cup != null)
            cup.AddTopping(ingredient);
    }

#if UNITY_EDITOR

    [ContextMenu("Setup Ingredient Interactions")]
    private void SetupIngredients()
    {
        SetupIngredient("Syrup_Mint", "Мята", false);
        SetupIngredient("Syrup_Apple", "Яблоко", false);
        SetupIngredient("Syrup_Lavender", "Лаванда", false);

        SetupIngredient("Topping_Gliter", "Блёстки", true);
        SetupIngredient("Topping_Flower", "Полевые цветы", true);
        SetupIngredient("Topping_Coconut", "Кокосовая стружка", true);
        SetupIngredient("Topping_Cinnamon", "Корица", true);

        UnityEditor.SceneManagement.EditorSceneManager
            .MarkSceneDirty(gameObject.scene);

        Debug.Log("Ingredient setup finished!");
    }

    private void SetupIngredient(
        string objectName,
        string ingredient,
        bool isTopping)
    {
        GameObject obj = GameObject.Find(objectName);

        if (obj == null)
        {
            Debug.LogWarning("Ingredient not found: " + objectName);
            return;
        }

        if (obj.GetComponentsInChildren<Collider>().Length == 0)
        {
            foreach (var mesh in
                obj.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.sharedMesh == null)
                    continue;

                var collider =
                    UnityEditor.Undo.AddComponent<BoxCollider>(
                        mesh.gameObject
                    );

                collider.center = mesh.sharedMesh.bounds.center;
                collider.size = mesh.sharedMesh.bounds.size;
            }
        }

        var interactable =
            obj.GetComponent<XRSimpleInteractable>();

        if (interactable == null)
        {
            interactable = UnityEditor.Undo
                .AddComponent<XRSimpleInteractable>(obj);
        }

        UnityEditor.Undo.RecordObject(
            interactable,
            "Setup Ingredient"
        );

        string method = isTopping
            ? nameof(AddTopping)
            : nameof(AddSyrup);

        for (int i = 0;
            i < interactable.selectEntered.GetPersistentEventCount();
            i++)
        {
            if (interactable.selectEntered.GetPersistentTarget(i) == this &&
                interactable.selectEntered.GetPersistentMethodName(i) == method)
                return;
        }

        if (isTopping)
        {
            UnityEditor.Events.UnityEventTools
                .AddStringPersistentListener(
                    interactable.selectEntered,
                    AddTopping,
                    ingredient
                );
        }
        else
        {
            UnityEditor.Events.UnityEventTools
                .AddStringPersistentListener(
                    interactable.selectEntered,
                    AddSyrup,
                    ingredient
                );
        }

        UnityEditor.EditorUtility.SetDirty(interactable);

        Debug.Log("Ingredient configured: " + objectName);
    }

#endif
}