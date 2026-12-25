using System;
using System.Collections.Generic;
using UnityEngine;

namespace DustBricks.Reforge
{
    // Native physics movement. No RectTransform or ReforgeNavigation participates in this controller.
    public sealed class ReforgeKitchenMotor : MonoBehaviour
    {
        public Rigidbody2D body;
        public BoxCollider2D feet;
        public SpriteRenderer visual;
        public ReforgeWalker walker;
        public ReforgeKitchenScene scene;
        public ReforgeArtCatalog art;
        public float speed = 3.2f;
        public Vector2 spriteSize = new Vector2(1.35f, 1.8f);
        private readonly List<Vector2> route = new List<Vector2>();
        private Action arrived;
        private Vector2 input;
        private float animationTime;
        private bool animationMoving;
        private float stuckFor;
        private bool facingRight;
        public bool Walking => route.Count > 0 || input.sqrMagnitude > .01f;
        public Vector2 MapPosition => (Vector2)scene.worldRoot.InverseTransformPoint(body.position) * 100;
        public bool Paused => scene.game == null || scene.game.HasOpenOverlay || walker.blocked ||
            DebugUnlockPanel.BlocksGameplayInput || ReforgeTestBench.IsOpen;

        public void Teleport(Vector2 mapPoint)
        {
            Stop();
            Vector2 local = mapPoint / 100;
            if (!scene.CanStand(local)) local = scene.FindFree(local);
            body.position = scene.worldRoot.TransformPoint(local);
            transform.position = new Vector3(body.position.x,body.position.y,transform.position.z);
            Physics2D.SyncTransforms();
        }
        public void Stop() { route.Clear(); arrived = null; input = Vector2.zero; stuckFor = 0; if(body!=null)body.velocity=Vector2.zero; }
        public void Go(Vector2 mapPoint, Action onArrival)
        {
            if (Paused) return;
            Stop();
            route.AddRange(scene.FindRoute(scene.worldRoot.InverseTransformPoint(body.position), mapPoint / 100));
            if (route.Count == 0) { scene.game.Toast("这里被挡住了，请绕过桌案再靠近。"); return; }
            arrived = onArrival;
        }
        private void Update()
        {
            if (body == null || scene == null || walker == null) return;
            if (Paused) { Stop(); walker.touch = Vector2.zero; Animate(false); return; }
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (walker.touch.sqrMagnitude > .01f) input = walker.touch;
            if (input.sqrMagnitude > 1) input.Normalize();
            if (input.sqrMagnitude > .01f) { route.Clear(); arrived = null; }
            // Velocity persists between physics ticks; position deltas do not.
            bool moving = body.velocity.sqrMagnitude > .0025f;
            if (Mathf.Abs(body.velocity.x) > .05f) facingRight = body.velocity.x > 0;
            Animate(moving);
        }
        private void FixedUpdate()
        {
            if (body == null || scene == null || Paused) { if(body!=null)body.velocity=Vector2.zero; return; }
            Vector2 direction = input;
            if (direction.sqrMagnitude < .01f && route.Count > 0)
            {
                Vector2 goal = scene.worldRoot.TransformPoint(route[0]);
                float distance = Vector2.Distance(body.position, goal);
                if (distance < .055f)
                {
                    route.RemoveAt(0);
                    if (route.Count == 0) { body.velocity = Vector2.zero; Action callback=arrived; arrived=null; callback?.Invoke(); return; }
                    goal = scene.worldRoot.TransformPoint(route[0]);
                }
                direction = (goal-body.position).normalized;
                // A dynamic obstacle must not leave a pending arrival callback running forever.
                if (body.velocity.sqrMagnitude < .0025f) stuckFor += Time.fixedDeltaTime; else stuckFor=0;
                if (stuckFor > .8f) { Stop(); scene.game.Toast("前方有障碍，可以用方向键绕行。"); return; }
            }
            body.velocity = direction * speed;
        }
        private void Animate(bool moving)
        {
            if (visual == null || art == null) return;
            var frames = moving ? art.run : art.idle;
            if (frames == null || frames.Length == 0) return;
            if (moving != animationMoving) { animationMoving=moving; animationTime=0; }
            else animationTime += Time.deltaTime;
            float fps=moving?11:5;
            animationTime %= frames.Length/fps;
            Sprite frame = frames[(int)(animationTime*fps) % frames.Length];
            if (frame == null) return;
            visual.sprite=frame; visual.flipX=facingRight;
            float scale=Mathf.Min(spriteSize.x/frame.bounds.size.x,spriteSize.y/frame.bounds.size.y);
            visual.transform.localScale=Vector3.one*scale;
            Vector3 offset=frame.bounds.center*scale;
            if(facingRight)offset.x=-offset.x;
            visual.transform.localPosition=new Vector3(0,frame.bounds.size.y*scale*.5f,0)-offset;
            visual.sortingOrder=100+Mathf.RoundToInt(-MapPosition.y/10);
        }
        private void OnDisable(){Stop();if(walker!=null)walker.touch=Vector2.zero;}
        private void OnApplicationPause(bool pause){if(pause){Stop();if(walker!=null)walker.touch=Vector2.zero;}}
        private void OnApplicationFocus(bool focus){if(!focus){Stop();if(walker!=null)walker.touch=Vector2.zero;}}
    }
}
