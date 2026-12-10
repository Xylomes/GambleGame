using UnityEngine;

// Génère les illustrations en attente, un peu à chaque frame (voir Proc.RequestArt)
public class ArtLoader : MonoBehaviour
{
    void Update() => Proc.ProcessPending();
}
