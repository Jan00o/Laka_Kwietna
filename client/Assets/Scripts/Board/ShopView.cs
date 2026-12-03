using System.Collections.Generic;
using System.Linq;
using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public sealed class ShopViewState
    {
        public static readonly ShopViewState Idle = new ShopViewState();

        public int? SelectedField { get; set; }

        public ISet<int> AffordableSlots { get; set; }

        public int? PendingSlot { get; set; }
    }

    public sealed class ShopView : MonoBehaviour
    {
        // Wymiary w jednostkach świata przy kamerze o rozmiarze ReferenceCameraSize.
        private const float FieldWidth = 1.6f;
        private const float TileRadius = 0.58f;
        private const float InsectRowY = -1.02f;
        private const float InsectSpacing = 0.5f;
        private const float InsectRadius = 0.22f;
        private const float CostRaise = 0.13f;
        private const float Padding = 0.22f;
        private const float ScreenMargin = 0.2f;
        private const float ReferenceCameraSize = 4f;

        // Te same proporcje żetonu co na łące (MeadowView): heks żetonu, obwódka i ikona.
        private const float SymbolTokenSize = 0.58f;
        private const float SymbolIconSize = 0.44f;
        private const float InsectIconSize = 0.76f;
        private const float InsectBorderSize = 1.14f;

        // Sklep leży nad łąką (MeadowView używa warstw 0–7).
        private const int PanelLayer = 20;
        private const int TileLayer = 21;
        private const int TokenLayer = 22;
        private const int OutlineLayer = 26;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<HitArea> _hitAreas = new List<HitArea>();
        private Camera _camera;
        private int _fieldCount = 3;
        private Rect? _screenRect;

        private float Width => (_fieldCount * FieldWidth) + Padding;

        private float Top => TileRadius + Padding;

        private float Bottom => InsectRowY - (InsectRadius * InsectBorderSize) - Padding;

        public void AttachTo(Camera viewCamera)
        {
            _camera = viewCamera;
            transform.SetParent(viewCamera.transform, false);
            transform.localRotation = Quaternion.identity;
            UpdateAnchor();
        }

        public void UpdateAnchor()
        {
            if (_camera == null)
            {
                return;
            }

            if (_screenRect is Rect target)
            {
                // Sklep wpasowany w prostokąt ekranu (piksele, początek w lewym górnym rogu), np. w panel interfejsu.
                var worldPerPixel = 2f * _camera.orthographicSize / Screen.height;
                var fit = Mathf.Min(target.width / Width, target.height / (Top - Bottom)) * worldPerPixel;
                var centerX = (target.center.x - (Screen.width / 2f)) * worldPerPixel;
                var centerY = ((Screen.height / 2f) - target.center.y) * worldPerPixel;
                transform.localScale = Vector3.one * fit;
                transform.localPosition = new Vector3(centerX, centerY - (((Top + Bottom) / 2f) * fit), 10f);
                return;
            }

            var scale = _camera.orthographicSize / ReferenceCameraSize;
            var halfHeight = _camera.orthographicSize;
            var halfWidth = halfHeight * _camera.aspect;
            transform.localScale = Vector3.one * scale;
            transform.localPosition = new Vector3(
                halfWidth - (((Width / 2f) + ScreenMargin) * scale),
                halfHeight - ((Top + ScreenMargin) * scale),
                10f);
        }

        public void FitTo(Rect? screenRect)
        {
            _screenRect = screenRect;
            UpdateAnchor();
        }

        private void LateUpdate() => UpdateAnchor();

        public void Render(Shop shop, ShopViewState state)
        {
            Clear();
            _fieldCount = shop.FieldCount;
            UpdateAnchor();

            Spawn("Tło sklepu", new Vector2(0f, (Top + Bottom) / 2f), HexSprites.Square, BoardPalette.ShopPanel, PanelLayer,
                new Vector2(Width / 2f, (Top - Bottom) / 2f));

            foreach (var field in shop.Fields)
            {
                DrawField(shop, field, state);
            }
        }

        public bool Contains(Camera viewCamera, Vector2 screenPoint) =>
            TryGetLocalPoint(viewCamera, screenPoint, out var p)
            && Mathf.Abs(p.x) <= Width / 2f && p.y <= Top && p.y >= Bottom;

        public bool TryGetItemAt(Camera viewCamera, Vector2 screenPoint, out int field, out int? slot)
        {
            field = -1;
            slot = null;
            if (!TryGetLocalPoint(viewCamera, screenPoint, out var p))
            {
                return false;
            }

            foreach (var area in _hitAreas)
            {
                if (Vector2.Distance(p, area.Center) <= area.Radius)
                {
                    field = area.Field;
                    slot = area.Slot;
                    return true;
                }
            }

            return false;
        }

        private void DrawField(Shop shop, ShopField field, ShopViewState state)
        {
            var f = field.Index;
            var center = TileCenter(f);
            var selected = state.SelectedField == f;
            _hitAreas.Add(new HitArea(f, null, center, TileRadius * 0.9f));

            if (field.Tile is TileKind tile)
            {
                Spawn($"Kafelek pola {f}", center, HexSprites.Hex, BoardPalette.Flower(tile.Color), TileLayer, TileRadius);
                Spawn($"Symbol pola {f}", center, HexSprites.Hex, BoardPalette.FlowerPale(tile.Color), TokenLayer, TileRadius * SymbolTokenSize);
                Spawn($"Symbol pola {f} ikona", center, HexSprites.InsectIcon(tile.Symbol), Color.white, TokenLayer + 1, TileRadius * SymbolIconSize);
            }
            else
            {
                Spawn($"Puste pole {f}", center, HexSprites.HexOutline, BoardPalette.EmptySlot, TileLayer, TileRadius);
            }

            if (selected)
            {
                Spawn($"Wybrane pole {f}", center, HexSprites.HexOutline, BoardPalette.Selected, OutlineLayer, TileRadius * 1.12f);
            }

            var lowestCost = Enumerable.Range(0, field.Slots.Count).Min(s => shop.CostOf(f, s));
            for (var s = 0; s < field.Slots.Count; s++)
            {
                var slotCenter = SlotCenter(f, s, raised: shop.CostOf(f, s) > lowestCost);
                _hitAreas.Add(new HitArea(f, s, slotCenter, InsectRadius * 1.3f));
                if (!(field.Slots[s] is InsectType insect))
                {
                    Spawn($"Puste miejsce {f}.{s}", slotCenter, HexSprites.HexOutline, BoardPalette.EmptySlot, TokenLayer, InsectRadius);
                    continue;
                }

                var luring = selected && state.AffordableSlots != null;
                var affordable = luring && state.AffordableSlots.Contains(s);
                var alpha = luring && !affordable ? BoardPalette.UnaffordableAlpha : 1f;

                Spawn($"Owad {f}.{s} obwódka", slotCenter, HexSprites.Hex, WithAlpha(BoardPalette.TokenBorder, alpha), TokenLayer, InsectRadius * InsectBorderSize);
                Spawn($"Owad {f}.{s}", slotCenter, HexSprites.Hex, WithAlpha(BoardPalette.Insect(insect), alpha), TokenLayer + 1, InsectRadius);
                Spawn($"Owad {f}.{s} ikona", slotCenter, HexSprites.InsectIcon(insect), WithAlpha(Color.white, alpha), TokenLayer + 2, InsectRadius * InsectIconSize);

                if (selected && state.PendingSlot == s)
                {
                    Spawn($"Wybrany owad {f}.{s}", slotCenter, HexSprites.HexOutline, BoardPalette.Selected, OutlineLayer, InsectRadius * 1.5f);
                }
                else if (affordable)
                {
                    Spawn($"Dostępny owad {f}.{s}", slotCenter, HexSprites.HexOutline, BoardPalette.AllowedFlower, OutlineLayer, InsectRadius * 1.4f);
                }
            }
        }

        private Vector2 TileCenter(int field) => new Vector2((field - ((_fieldCount - 1) / 2f)) * FieldWidth, 0f);

        private Vector2 SlotCenter(int field, int slot, bool raised) =>
            TileCenter(field) + new Vector2((slot - 1) * InsectSpacing, InsectRowY + (raised ? CostRaise : 0f));

        private bool TryGetLocalPoint(Camera viewCamera, Vector2 screenPoint, out Vector2 local)
        {
            var ray = viewCamera.ScreenPointToRay(screenPoint);
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(ray, out var distance))
            {
                local = default;
                return false;
            }

            local = transform.InverseTransformPoint(ray.GetPoint(distance));
            return true;
        }

        private void Spawn(string objectName, Vector2 position, Sprite sprite, Color color, int order, float scale) =>
            Spawn(objectName, position, sprite, color, order, Vector2.one * scale);

        private void Spawn(string objectName, Vector2 position, Sprite sprite, Color color, int order, Vector2 scale)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;

            _spawned.Add(go);
        }

        private readonly struct HitArea
        {
            public HitArea(int field, int? slot, Vector2 center, float radius)
            {
                Field = field;
                Slot = slot;
                Center = center;
                Radius = radius;
            }

            public int Field { get; }

            public int? Slot { get; }

            public Vector2 Center { get; }

            public float Radius { get; }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private void Clear()
        {
            _hitAreas.Clear();
            foreach (var go in _spawned)
            {
                if (Application.isPlaying)
                {
                    Destroy(go);
                }
                else
                {
                    DestroyImmediate(go);
                }
            }

            _spawned.Clear();
        }
    }
}
