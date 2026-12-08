using Autohand;
using TMPro;
using UnityEngine;

/// <summary>
/// Panel de la escena Prueba_AutoHand: muestra la última interacción recibida y el valor de la válvula.
/// Los objetos de la escena llaman a Registrar(texto) desde sus eventos en el Inspector.
/// </summary>
public class PruebaInteracciones : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textoEvento;
    [SerializeField] private TextMeshProUGUI textoValvula;
    [SerializeField] private PhysicsGadgetHingeAngleReader valvula;

    public string UltimoEvento { get; private set; } = "";

    public void Registrar(string evento)
    {
        UltimoEvento = evento;
        textoEvento.text = evento;
        Debug.Log("[PruebaInteracciones] " + evento);
    }

    private void Update()
    {
        textoValvula.SetText("Válvula: {0:2}", valvula.GetValue());
    }
}
