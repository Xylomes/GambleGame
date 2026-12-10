using UnityEngine;

// Fait tourner l'objet en continu
public class Spinner : MonoBehaviour
{
    public float speed = 20f;
    void Update() => transform.Rotate(0f, 0f, speed * Time.deltaTime);
}
