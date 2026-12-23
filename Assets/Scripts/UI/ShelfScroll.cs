using UnityEngine.EventSystems;
using UnityEngine.UI;

// Défilement horizontal d'une étagère de la collection, posé dans un défilement vertical :
// si le doigt part surtout de haut en bas, c'est toute la page qui défile.
public class ShelfScroll : ScrollRect
{
    ScrollRect parentScroll;
    bool toParent;

    ScrollRect Parent => parentScroll != null ? parentScroll : parentScroll = transform.parent.GetComponentInParent<ScrollRect>();

    public override void OnInitializePotentialDrag(PointerEventData e) { base.OnInitializePotentialDrag(e); Parent.OnInitializePotentialDrag(e); }

    public override void OnBeginDrag(PointerEventData e)
    {
        var d = e.position - e.pressPosition;
        toParent = System.Math.Abs(d.y) > System.Math.Abs(d.x);
        if (toParent) Parent.OnBeginDrag(e); else base.OnBeginDrag(e);
    }
    public override void OnDrag(PointerEventData e) { if (toParent) Parent.OnDrag(e); else base.OnDrag(e); }
    public override void OnEndDrag(PointerEventData e) { if (toParent) Parent.OnEndDrag(e); else base.OnEndDrag(e); }
    public override void OnScroll(PointerEventData e) => Parent.OnScroll(e);   // molette
}
