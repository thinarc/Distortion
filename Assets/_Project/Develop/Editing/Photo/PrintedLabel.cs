using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace _Project.Develop.Editing.Photo
{
    // Split a simple UI Image around its printed area. The middle samples clean paper
    // from the same sprite, so the original material, lighting and fade apply only once.
    internal sealed class PrintedLabel : BaseMeshEffect
    {
        private TMP_Text _text;
        private Vector2[] _corners;
        private Vector2 _sample;

        public void Configure(TMP_Text text, Vector2 sample, params Vector2[] corners)
        {
            _text = text;
            _sample = sample;
            _corners = corners;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || !_text || !_text.gameObject.activeSelf || mesh.currentVertCount != 4) return;

            // Coordinates are in the original artwork, measured from the top left.
            var bl = UIVertex.simpleVert;
            var tr = UIVertex.simpleVert;
            mesh.PopulateUIVertex(ref bl, 0);
            mesh.PopulateUIVertex(ref tr, 2);
            var size = graphic.rectTransform.rect.size;
            Vector2 Unit(Vector2 p) => new(p.x / size.x, 1 - p.y / size.y);
            Vector2 UV(Vector2 p) => (Vector2)bl.uv0 + Vector2.Scale((Vector2)(tr.uv0 - bl.uv0), Unit(p));

            mesh.Clear();
            mesh.AddVert(bl);
            var tl = bl;
            tl.position.y = tr.position.y;
            tl.uv0.y = tr.uv0.y;
            mesh.AddVert(tl);
            mesh.AddVert(tr);
            var br = tr;
            br.position.y = bl.position.y;
            br.uv0.y = bl.uv0.y;
            mesh.AddVert(br);

            for (var i = 0; i < 4; i++)
            {
                var v = bl;
                v.position = (Vector2)bl.position + Vector2.Scale(tr.position - bl.position, Unit(_corners[i]));
                v.uv0 = UV(_corners[i]);
                mesh.AddVert(v);
            }

            for (var i = 0; i < 4; i++)
            {
                var next = (i + 1) % 4;
                mesh.AddTriangle(i, next, next + 4);
                mesh.AddTriangle(i, next + 4, i + 4);
                var v = bl;
                mesh.PopulateUIVertex(ref v, i + 4);
                v.uv0 = UV(_sample);
                mesh.AddVert(v);
            }
            mesh.AddTriangle(8, 9, 10);
            mesh.AddTriangle(8, 10, 11);
        }
    }
}
