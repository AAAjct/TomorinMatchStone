using UnityEngine;
using UnityEngine.UI;

namespace PenguinQuarry
{
    // One mesh per texture. Changing a particle never moves or invalidates a child RectTransform.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuarryParticles : MaskableGraphic
    {
        Mesh mesh;
        Vector3[] positions;
        Vector2[] uvs;
        Color32[] colors;
        int[] indices;
        int count, uploaded;
        Texture atlas;
        public override Texture mainTexture => atlas ? atlas : Texture2D.whiteTexture;

        public static QuarryParticles Create(RectTransform parent,string name,int capacity,Texture texture=null)
        {
            var layer=QuarryUI.Area(parent,name,0,0,920,900).gameObject.AddComponent<QuarryParticles>();
            layer.raycastTarget=false;
            layer.mesh=new Mesh { name=name };
            layer.mesh.MarkDynamic();
            layer.positions=new Vector3[capacity*4];
            layer.uvs=new Vector2[capacity*4];
            layer.colors=new Color32[capacity*4];
            layer.indices=new int[capacity*6];
            for(int i=0;i<capacity;i++)
            {
                int n=i*6, v=i*4;
                layer.indices[n]=layer.indices[n+3]=v;
                layer.indices[n+1]=v+1;
                layer.indices[n+2]=layer.indices[n+4]=v+2;
                layer.indices[n+5]=v+3;
            }
            layer.atlas=texture;
            return layer;
        }

        public void Clear()
        {
            if (count==0) return;
            count=0;
            SetVerticesDirty();
        }

        public void Add(Vector2 center,float size,float radians,Color32 tint,Rect uv=default)
        {
            if (count==0) SetVerticesDirty();
            int i=count++*4;
            var x=new Vector2(Mathf.Cos(radians),Mathf.Sin(radians))*(size*.5f);
            var y=new Vector2(-x.y,x.x);
            colors[i]=colors[i+1]=colors[i+2]=colors[i+3]=tint;
            if (!atlas)
            {
                // A tapered stone splinter, not a rotating square marker.
                positions[i]=center-x-y*.46f;
                positions[i+1]=center-x*.48f+y*.68f;
                positions[i+2]=center+x;
                positions[i+3]=center+x*.21f-y*.31f;
                return;
            }
            positions[i]=center-x-y;
            positions[i+1]=center-x+y;
            positions[i+2]=center+x+y;
            positions[i+3]=center+x-y;
            uvs[i]=uv.min;
            uvs[i+1]=new Vector2(uv.xMin,uv.yMax);
            uvs[i+2]=uv.max;
            uvs[i+3]=new Vector2(uv.xMax,uv.yMin);
        }

        protected override void UpdateGeometry()
        {
            if (!mesh || count==0) { canvasRenderer.SetMesh(null); return; }
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uvs);
            if (uploaded!=count)
            {
                uploaded=count;
                mesh.SetTriangles(indices,0,6*count,0,false);
            }
            mesh.RecalculateBounds();
            canvasRenderer.SetMesh(mesh);
        }

        protected override void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            base.OnDestroy();
        }
    }
}
