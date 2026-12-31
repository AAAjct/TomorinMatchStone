using UnityEngine;
using UnityEngine.UI;

namespace PenguinQuarry
{
    public sealed class QuarryPenguin : RawImage
    {
        // Mirrored side view, 300 x 315. Each frame starts with head centre and roll,
        // followed by horizontal slices (back, belly seam, front, height from top).
        // Positions include recoil; the feet swing with the body rather than driving its translation.
        static readonly Vector4[,] Poses={
            {new(145,114,0,0),new(88,155,162,180),new(78,145,154,196),new(68,135,150,216),new(66,122,145,234),new(66,102,145,252),
             new(66,90,144,267),new(71,86,139,283),new(83,91,127,294),new(89,96,117,297),new(88,98,115,312)},
            {new(144,135,8,0),new(79,153,160,191),new(68,142,152,204),new(58,134,145,218),new(51,117,135,238),new(46,94,128,255),
             new(43,76,122,269),new(46,67,114,284),new(57,66,101,295),new(62,67,90,298),new(61,71,88,313)},
            {new(148,118,6,0),new(99,163,170,181),new(90,154,163,196),new(81,148,162,218),new(78,137,158,233),new(78,117,159,251),
             new(79,105,157,266),new(85,101,151,282),new(99,106,138,294),new(105,111,131,297),new(104,114,131,312)},
            {new(124,98,-3,0),new(86,144,152,166),new(86,145,157,184),new(86,147,163,206),new(87,141,176,223),new(92,130,188,241),
             new(103,128,192,255),new(119,139,187,273),new(143,153,178,289),new(151,156,173,296),new(151,161,178,311)},
            {new(98,101,-5,0),new(65,118,132,167),new(67,125,140,184),new(71,128,149,203),new(75,126,162,218),new(81,119,177,234),
             new(92,116,188,248),new(114,133,189,265),new(143,158,185,282),new(158,164,182,291),new(163,173,190,309)},
            {new(105,99,-2,0),new(69,121,134,164),new(69,126,140,182),new(72,127,146,203),new(75,124,161,218),new(81,118,176,234),
             new(92,115,186,248),new(112,130,187,265),new(140,153,182,282),new(154,160,179,292),new(158,168,185,310)},
        };
        // Corresponding contours on the redrawn 216 x 324 sprite.
        static readonly Vector4[] Art={
            new(108,70,0,0), new(72,124,132,140), new(64,117,136,172),
            new(58,112,139,195), new(53,97,145,225), new(54,88,150,240),
            new(60,82,153,255), new(72,90,146,280), new(85,101,135,300),
            new(96,106,129,308), new(104,120,136,324)
        };
        public const float Duration=7f/30f;
        public QuarryGuitar guitar;
        public bool custom;
        float frame=-1;

        float gripAngle;

        public void Sample(float remaining,int length,float? strikeAngle=null)
        {
            float next=remaining>0 ? (Duration-remaining)*30 : 0;
            if (next!=frame)
            {
                frame=next;
                SampleGrip();
                SetVerticesDirty();
            }

            var neck=guitar.rectTransform;
            float width=1.6f*length;
            if (neck.sizeDelta.x!=width) neck.sizeDelta=new Vector2(width,68);
            neck.localRotation=Quaternion.Euler(0,0,strikeAngle ?? gripAngle);
        }

        void SampleGrip()
        {
            // Follow the lower belly slice, including the blend back to idle.
            var belly=Landmark(6,Pose);
            var grip=Vector2.Lerp(new Vector2(134,311)+.88f*new Vector2(Art[6].y-108,Art[6].w-324),
                new Vector2(belly.y,belly.w),Weight);
            guitar.rectTransform.anchoredPosition=new Vector2((grip.x+12)*rectTransform.rect.width/300,
                -grip.y*rectTransform.rect.height/315);
            gripAngle=5+Weight*(belly.z-158)*.13f;
        }

        float Pose => Mathf.Clamp(frame-1,0,Poses.GetLength(0)-1);
        float Weight => Mathf.Clamp01(Mathf.Min(frame,Poses.GetLength(0)+1-frame));

        static Vector4 Landmark(int row, float pose)
        {
            int i=Mathf.Min((int)pose,Poses.GetLength(0)-2);
            return Vector4.Lerp(Poses[i,row],Poses[i+1,row],pose-i);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=rectTransform.rect;
            // Frame zero is the unwarped sprite. Blend into it at both ends of the swing.
            float pose=Pose, weight=Weight;
            var head=Landmark(0,pose);
            var turn=Quaternion.Euler(0,0,head.z);
            if(custom)
            {
                // Keep imported art rigid: the original belly seams only match the default sprite.
                float scale=Mathf.Min(216f/texture.width,324f/texture.height)*.88f;
                float half=texture.width*scale*.5f, height=texture.height*scale;
                var pivot=Vector2.Lerp(new Vector2(134,311),new Vector2(head.x,head.y+197),weight);
                pivot.y=Mathf.Min(311,pivot.y);
                var rotation=Quaternion.Euler(0,0,head.z*weight);
                void Corner(float u,float v)
                {
                    var p=pivot+(Vector2)(rotation*new Vector2((2*u-1)*half,-v*height));
                    mesh.AddVert(new Vector2(rect.xMin+p.x*rect.width/300,rect.yMax-p.y*rect.height/315),
                        color,new Vector2(u,v));
                }
                Corner(0,1); Corner(1,1); Corner(0,0); Corner(1,0);
                mesh.AddTriangle(0,1,2);
                mesh.AddTriangle(2,1,3);
                return;
            }
            const int columns=18;
            for (int i=0;i<=Art.Length;i++)
            {
                int row=Mathf.Max(0,i-1);
                var src=Art[row];
                var dst=Landmark(row,pose);
                float y=i==1 ? 120 : src.w;
                for (int k=0;k<=columns;k++)
                {
                    float u=k/(float)columns;
                    float x=u*216;
                    Vector2 p;
                    if (row==0)
                        p=(Vector2)head+(Vector2)(turn*new Vector2(x-src.x,y-src.y));
                    else
                    {
                        // Pin the cream/black boundary as the lower body folds forward.
                        float scale=x<src.y ? (dst.y-dst.x)/(src.y-src.x) : (dst.z-dst.y)/(src.z-src.y);
                        p=new Vector2(dst.y+(x-src.y)*scale,dst.w);
                    }
                    var idle=new Vector2(134,311)+.88f*new Vector2(x-108,y-324);
                    p=Vector2.Lerp(idle,p,weight);
                    mesh.AddVert(new Vector2(rect.xMin+p.x*rect.width/300,rect.yMax-p.y*rect.height/315),
                        color,new Vector2(u,1-y/324));
                    if (i==0 || k==0) continue;
                    int j=mesh.currentVertCount-1;
                    int above=j-columns-1;
                    mesh.AddTriangle(above-1,above,j-1);
                    mesh.AddTriangle(j-1,above,j);
                }
            }
        }
    }
}