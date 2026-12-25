using UnityEngine;
using UnityEngine.UI;
namespace DustBricks.Reforge
{
    /// <summary>每个路段保存独立地景、道路多边形和出口，不运行时重画道路。</summary>
    public sealed class ReforgeRoadStage : MonoBehaviour
    {
        public string locationName;
        public Vector2 entry = new Vector2(960, -850);
        public Vector2[] exits;
        public ReforgeWalkRegion[] walkRegions;
        public bool keepLabelsAboveRoad = true;
        public Image landscape;
        public ReforgeRoadExit[] routeLabels;
        public Vector2 observationPoint = new Vector2(960, -620);
        public float observationRadius = 195;
        public bool CanObserve(Vector2 position) => Vector2.Distance(position, observationPoint) <= observationRadius;
        public ReforgeRoadExit NearestSound(Vector2 position)=>NearestRoute(position);
        public ReforgeRoadExit NearestRoute(Vector2 position)
        {
            ReforgeRoadExit nearest = null; float best = float.MaxValue;
            if (routeLabels == null) return null;
            foreach (var route in routeLabels)
            {
                if (route == null) continue;
                float distance = route.LabelDistance(position);
                if (distance <= route.revealRadius && distance < best) { best = distance; nearest = route; }
            }
            return nearest;
        }
        public ReforgeRoadExit NearestExit(Vector2 position)
        {
            ReforgeRoadExit nearest = null; float best = float.MaxValue;
            if (routeLabels == null) return null;
            foreach (var route in routeLabels)
            {
                if (route == null) continue;
                float distance = Vector2.Distance(position, route.approachPoint);
                if (distance <= route.crossingRadius && distance < best) { best = distance; nearest = route; }
            }
            return nearest;
        }
        public bool CanManualAdvance(Vector2 candidate)
        {
            if (routeLabels == null || routeLabels.Length == 0) return true;
            float upperLimit = float.MinValue;
            foreach (var route in routeLabels)
                if (route != null) upperLimit = Mathf.Max(upperLimit, route.labelPoint.y);
            // World Y is negative upward. The player may approach the fork, but cannot walk above it manually.
            return candidate.y <= upperLimit + 78f;
        }
    }
}
