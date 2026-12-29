using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PassoSvelto : MonoBehaviour
{
    [SerializeField] MonoBehaviour movimento;
    [SerializeField] float velocitaNormale = 1.4f;
    [SerializeField] float velocitaSvelta = 2.2f;

    InputAction shift;
    PropertyInfo proprietaVelocita;

    void Awake()
    {
        if (movimento == null)
            movimento = GetComponent("DynamicMoveProvider") as MonoBehaviour;

        if (movimento != null)
        {
            proprietaVelocita = movimento.GetType().GetProperty(
                "moveSpeed",
                BindingFlags.Instance | BindingFlags.Public
            );
        }

        shift = new InputAction("Passo svelto", InputActionType.Button);
        shift.AddBinding("<Keyboard>/leftShift");
        shift.AddBinding("<Keyboard>/rightShift");
    }

    void OnEnable()
    {
        shift.Enable();
    }

    void OnDisable()
    {
        shift.Disable();
    }

    void Update()
    {
        if (proprietaVelocita == null || movimento == null)
            return;

        float velocita = shift.IsPressed()
            ? velocitaSvelta
            : velocitaNormale;

        proprietaVelocita.SetValue(movimento, velocita);
    }
}