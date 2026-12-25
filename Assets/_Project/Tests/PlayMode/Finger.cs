using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>
    /// Ngón tay chạm vào giữa một nút qua EventSystem, nên nút bị che, nằm ngoài màn hình hoặc
    /// đang bị khóa thao tác sẽ làm bài kiểm thử hỏng.
    /// </summary>
    internal static class Finger
    {
        private static PointerEventData s_pointer;
        private static GameObject s_pressed;

        public static void Press(Component root, string name)
        {
            Transform[] found = root.GetComponentsInChildren<Transform>(false).Where(t => t.name == name).ToArray();
            Assert.AreEqual(1, found.Length, $"[ARLT] Phải có đúng một {name} đang hiện trong {root.name}.");
            Press(found[0]);
        }

        public static void Press(Transform target)
        {
            string problem = WhyUntouchable(target, out s_pointer, out GameObject touched);
            Assert.IsNull(problem, $"[ARLT] {problem}");
            s_pressed = ExecuteEvents.ExecuteHierarchy(touched, s_pointer, ExecuteEvents.pointerDownHandler);
        }

        public static void Release() => ExecuteEvents.Execute(s_pressed, s_pointer, ExecuteEvents.pointerUpHandler);

        public static void Tap(Component root, string name)
        {
            Press(root, name);
            Click();
        }

        public static void Tap(Transform target)
        {
            Press(target);
            Click();
        }

        /// <summary>Lý do không chạm được vào giữa một nút; null nếu chạm được.</summary>
        public static string WhyUntouchable(Transform target) => WhyUntouchable(target, out _, out _);

        private static void Click()
        {
            Release();
            ExecuteEvents.Execute(s_pressed, s_pointer, ExecuteEvents.pointerClickHandler);
        }

        private static string WhyUntouchable(Transform target, out PointerEventData pointer, out GameObject touched)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)target;
            pointer = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)),
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            touched = hits.Count > 0 ? hits[0].gameObject : null;
            if (touched == null) return $"Không chạm được vào {target.name} tại {pointer.position}.";
            return touched.transform.IsChildOf(target) ? null : $"{target.name} bị {touched.name} che.";
        }
    }
}
