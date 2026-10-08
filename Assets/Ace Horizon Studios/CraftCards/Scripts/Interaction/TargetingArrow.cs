using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace CraftCards
{
    /// <summary>
    /// Draws a UI-based spline/arrow from a starting point to the mouse cursor.
    /// Spawns UI Images (dots) to form the curve, compatible with Overlay Canvases.
    /// </summary>
    public class TargetingArrow : MonoBehaviour
    {
        [SerializeField] private int _segmentCount = 20;
        [SerializeField] private float _curveHeight = 200f; // UI pixels
        [SerializeField] private Sprite _dotSprite;
        [SerializeField] private float _dotSize = 20f;
        
        private List<RectTransform> _dots = new List<RectTransform>();
        private bool _isDrawing = false;
        
        private void Awake()
        {
            // Initialize pool of dots
            for (int i = 0; i < _segmentCount; i++)
            {
                GameObject dotObj = new GameObject($"Dot_{i}", typeof(RectTransform), typeof(Image));
                dotObj.transform.SetParent(this.transform, false);
                
                RectTransform rt = dotObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(_dotSize, _dotSize);
                
                Image img = dotObj.GetComponent<Image>();
                img.sprite = _dotSprite;
                img.color = Color.white; // Or any target color
                img.raycastTarget = false;
                
                dotObj.SetActive(false);
                _dots.Add(rt);
            }
        }
        
        public void DrawArrow(Vector3 startPos, Vector3 endPos)
        {
            _isDrawing = true;
            
            // Adjust curve dynamically based on distance and inspector setting
            float distance = Vector3.Distance(startPos, endPos);
            float dynamicCurveHeight = distance * (_curveHeight / 200f); // Scale curve based on stretch
            
            Vector3 midPoint = (startPos + endPos) / 2f;
            midPoint.y += dynamicCurveHeight; 
            
            for (int i = 0; i < _segmentCount; i++)
            {
                float t = i / (float)(_segmentCount - 1);
                Vector3 point = CalculateBezierPoint(t, startPos, midPoint, endPos);
                
                _dots[i].gameObject.SetActive(true);
                _dots[i].position = point;
                
                // Optional: Look at next point
                if (i < _segmentCount - 1)
                {
                    float nextT = (i + 1) / (float)(_segmentCount - 1);
                    Vector3 nextPoint = CalculateBezierPoint(nextT, startPos, midPoint, endPos);
                    Vector3 dir = (nextPoint - point).normalized;
                    if (dir != Vector3.zero)
                    {
                        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        _dots[i].rotation = Quaternion.Euler(0, 0, angle);
                    }
                }
            }
        }
        
        public void HideArrow()
        {
            if (!_isDrawing) return;
            _isDrawing = false;
            
            foreach (var dot in _dots)
            {
                dot.gameObject.SetActive(false);
            }
        }
        
        private Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
        {
            float u = 1 - t;
            float tt = t * t;
            float uu = u * u;
            Vector3 p = uu * p0; 
            p += 2 * u * t * p1; 
            p += tt * p2; 
            return p;
        }
    }
}
