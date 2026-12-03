using System.Collections.Generic;
using LakaKwietna.Core.Domain;
using UnityEngine;

namespace LakaKwietna.Client.Board
{
    public sealed class MeadowView : MonoBehaviour
    {
        // Kolejność rysowania warstw. Żeton zajmuje trzy: obwódkę, heks i ikonę.
        private const int AllowedLayer = 0;
        private const int TileLayer = 1;
        private const int TokenLayer = 2;
        private const int OutlineLayer = 6;
        private const int HoverLayer = 7;

        // Rozmiary względem promienia pola. Ikona mieści się w heksie żetonu razem z marginesem.
        private const float TokenSize = 0.58f;
        private const float TokenBorderWidth = 0.06f;
        private const float IconSize = 0.44f;

        [SerializeField]
        [Tooltip("Odległość od środka heksa do wierzchołka, w jednostkach świata.")]
        private float hexSize = 0.5f;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private SpriteRenderer _hover;

        public float HexSize => hexSize;

        public void ShowHover(HexCoord? hex)
        {
            if (_hover == null)
            {
                var go = new GameObject("Pole pod kursorem");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * hexSize;
                _hover = go.AddComponent<SpriteRenderer>();
                _hover.sprite = HexSprites.HexOutline;
                _hover.color = BoardPalette.Hover;
                _hover.sortingOrder = HoverLayer;
            }

            _hover.gameObject.SetActive(hex.HasValue);
            if (hex is HexCoord shown)
            {
                _hover.transform.localPosition = HexLayout.ToWorld(shown, hexSize);
            }
        }

        public void Render(Meadow meadow, IEnumerable<HexCoord> allowed, HexCoord? selected = null)
        {
            Clear();

            foreach (var hex in allowed)
            {
                // Dozwolony kwiat (np. do zapylenia) dostaje obwódkę nad kafelkiem, bo kafelek zasłoniłby podświetlenie.
                if (meadow[hex].HasFlower)
                {
                    Spawn($"Dozwolony kwiat {hex}", hex, HexSprites.HexOutline, BoardPalette.AllowedFlower, OutlineLayer, 0.95f);
                }
                else
                {
                    Spawn($"Dozwolone {hex}", hex, HexSprites.Hex, BoardPalette.Allowed, AllowedLayer, 0.94f);
                }
            }

            if (selected is HexCoord chosen)
            {
                Spawn($"Wybrane {chosen}", chosen, HexSprites.HexOutline, BoardPalette.Selected, OutlineLayer, 0.95f);
            }

            foreach (var entry in meadow.Cells)
            {
                DrawCell(entry.Key, entry.Value);
            }
        }

        public bool TryGetHexAt(Camera viewCamera, Vector2 screenPoint, out HexCoord hex)
        {
            var ray = viewCamera.ScreenPointToRay(screenPoint);
            var plane = new Plane(transform.forward, transform.position);
            if (!plane.Raycast(ray, out var distance))
            {
                hex = default;
                return false;
            }

            var local = transform.InverseTransformPoint(ray.GetPoint(distance));
            hex = HexLayout.FromWorld(local, hexSize);
            return true;
        }

        private void DrawCell(HexCoord hex, Cell cell)
        {
            if (cell.Tile is TileKind tile)
            {
                Spawn($"Kafelek {hex} {tile}", hex, HexSprites.Hex, BoardPalette.Flower(tile.Color), TileLayer, 0.95f);

                // Symbol wabienia widać tylko na kwiecie bez owada (aktywny symbol, R20):
                // ikona owada, który może tu usiąść, na heksie w wybielonym kolorze tego kwiatu, bez obwódki.
                if (cell.ActiveSymbol is InsectType symbol)
                {
                    DrawToken($"Symbol {hex} {symbol}", hex, symbol, BoardPalette.FlowerPale(tile.Color), false);
                }
            }

            if (cell.Insect is InsectType insect)
            {
                DrawToken($"Owad {hex} {insect}", hex, insect, BoardPalette.Insect(insect), true);
            }
        }

        // Mniejszy heks z czarną ikoną owada. Obwódka to ciemny heks pod spodem, odrobinę większy.
        private void DrawToken(string objectName, HexCoord hex, InsectType insect, Color fill, bool withBorder)
        {
            if (withBorder)
            {
                Spawn($"{objectName} obwódka", hex, HexSprites.Hex, BoardPalette.TokenBorder, TokenLayer, TokenSize + TokenBorderWidth);
            }

            Spawn(objectName, hex, HexSprites.Hex, fill, TokenLayer + 1, TokenSize);
            Spawn($"{objectName} ikona", hex, HexSprites.InsectIcon(insect), Color.white, TokenLayer + 2, IconSize);
        }

        private void Spawn(string objectName, HexCoord hex, Sprite sprite, Color color, int order, float scale)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = HexLayout.ToWorld(hex, hexSize);
            go.transform.localScale = Vector3.one * (hexSize * scale);

            var spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = order;

            _spawned.Add(go);
        }

        private void Clear()
        {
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
