using UnityEngine;

// Objeto oculto criado pelo TimeScaleController para encerrar o hit-stop.
public class TimeScaleRunner : MonoBehaviour
{
    void Update() => TimeScaleController.Tick();
}
