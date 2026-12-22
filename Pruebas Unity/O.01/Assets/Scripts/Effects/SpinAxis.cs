using UnityEngine;

// Gira sin parar sobre un eje propio. Para las aspas de los ventiladores del invernadero.
public class SpinAxis : MonoBehaviour
{
    [SerializeField] private Vector3 axis = Vector3.forward;
    [SerializeField] private float degreesPerSecond = 140f;

    void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
