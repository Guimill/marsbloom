using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// A track belt: rubber links with grousers running round two sprockets (a stadium-shaped loop in the
    /// unit's Y/Z plane), moved along by the distance the vehicle travels (Advance). Front = +Z.
    public class TrackBelt : MonoBehaviour
    {
        public const float Half = 0.17f;       // sprockets at z = ±Half
        public const float Axle = 0.13f;       // their height
        const float R = 0.119f;                // radius of the links' centre line round a sprocket
        const int Links = 26;
        readonly List<Transform> links = new List<Transform>();
        float offset;
        static float Length => 4f * Half + 2f * Mathf.PI * R;

        public void Build(Material rubber, Material grouser)
        {
            for (int i = 0; i < Links; i++)
            {
                var l = new GameObject("Link").transform;
                l.SetParent(transform, false);
                Toy.Box(l, rubber, Vector3.zero, new Vector3(0.125f, 0.022f, Length / Links * 0.88f), 0.006f);
                Toy.Box(l, grouser, new Vector3(0f, -0.016f, 0f), new Vector3(0.12f, 0.012f, 0.014f), 0.003f);     // outside (-Y)
                links.Add(l);
            }
            Place();
        }

        /// The vehicle moved forwards by `d` metres: on the ground the belt stays put, so round the loop it runs backwards.
        public void Advance(float d)
        {
            offset = Mathf.Repeat(offset - d, Length);
            Place();
        }

        void Place()
        {
            float step = Length / Links;
            for (int i = 0; i < links.Count; i++)
            {
                At(Mathf.Repeat(offset + i * step, Length), out var p, out var tangent, out var outward);
                links[i].localPosition = p;
                links[i].localRotation = Quaternion.LookRotation(tangent, -outward);     // grouser (local -Y) faces out
            }
        }

        /// Point on the loop at arc length s: bottom run (front-wards), front arc, top run (back-wards), rear arc.
        static void At(float s, out Vector3 p, out Vector3 tangent, out Vector3 outward)
        {
            float run = 2f * Half, arc = Mathf.PI * R;
            if (s < run)
            {
                p = new Vector3(0f, Axle - R, -Half + s); tangent = Vector3.forward; outward = Vector3.down; return;
            }
            s -= run;
            if (s < arc)
            {
                float a = -Mathf.PI * 0.5f + s / R;
                outward = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                p = new Vector3(0f, Axle, Half) + outward * R;
                tangent = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)); return;
            }
            s -= arc;
            if (s < run)
            {
                p = new Vector3(0f, Axle + R, Half - s); tangent = Vector3.back; outward = Vector3.up; return;
            }
            s -= run;
            {
                float a = Mathf.PI * 0.5f + s / R;
                outward = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                p = new Vector3(0f, Axle, -Half) + outward * R;
                tangent = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a));
            }
        }
    }
}
