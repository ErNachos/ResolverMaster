using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ResolverMaster.Games.Chameleon.View
{
    /// <summary>An invisible area over the grid that reports where it was tapped (in its own local coordinates).</summary>
    public sealed class ChameleonTapArea : Graphic, IPointerClickHandler
    {
        public event Action<Vector2> Tapped;

        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();

        public void OnPointerClick(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var p)) Tapped?.Invoke(p);
        }
    }
}
