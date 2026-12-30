using System.Collections;
using System.Collections.Generic;
using DeckBound.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeckBound.UI
{
    // Marire usoara la hover pe cartile de recompensa.
    public class RewardCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Vector3 baseScale;

        private void Awake() => baseScale = transform.localScale;
        public void OnPointerEnter(PointerEventData eventData) => transform.localScale = baseScale * 1.1f;
        public void OnPointerExit(PointerEventData eventData) => transform.localScale = baseScale;
    }
}
