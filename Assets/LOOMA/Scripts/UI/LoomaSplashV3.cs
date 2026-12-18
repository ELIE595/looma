using UnityEngine;

namespace Looma
{
    // Habillage de l'ouverture. LoomaSplash conserve la durée, la musique et le verrou des gestes.
    public sealed class LoomaSplashV3 : MonoBehaviour
    {
        Texture2D _gradient, _ring, _logo;
        GUIStyle _label;
        LoomaSplash _splash;
        LoomaLogoStageV3 _stage;
        float _start;

        void Awake()
        {
            _start = Time.unscaledTime;
            _splash = GetComponent<LoomaSplash>();
            _stage = new LoomaLogoStageV3();
            _logo = Resources.Load<Texture2D>("StudioStonyV3/Logo_v3");
            _gradient = new Texture2D(128, 256, TextureFormat.RGBA32, false);
            _gradient.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[128*256];
            var edge = new Color32(83, 145, 154, 255);
            var center = new Color32(246, 242, 224, 255);
            for (int y=0; y<256; y++)
                for (int x=0; x<128; x++)
                {
                    float dx=(x/127f-.5f)*1.2f, dy=(y/255f-.55f)*1.45f;
                    float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sqrt(dx*dx+dy*dy)));
                    pixels[y*128+x]=Color.Lerp(center,edge,t);
                }
            _gradient.SetPixels(pixels); _gradient.Apply(false, true);
            _ring = new Texture2D(128,128,TextureFormat.RGBA32,false);
            _ring.wrapMode = TextureWrapMode.Clamp;
            pixels = new Color[128*128];
            for (int y=0; y<128; y++)
                for (int x=0; x<128; x++)
                {
                    float dx=(x-63.5f)/63.5f, dy=(y-63.5f)/63.5f;
                    float r=Mathf.Sqrt(dx*dx+dy*dy);
                    float a=Mathf.Clamp01(1f-Mathf.Abs(r-.94f)*95f);
                    pixels[y*128+x]=new Color(1,1,1,a);
                }
            _ring.SetPixels(pixels); _ring.Apply(false,true);
        }

        void Update()
        {
            if (!LoomaSplash.Active) { Destroy(this); return; }
            _stage?.Animate(Time.unscaledTime - _start);
        }

        void OnGUI()
        {
            if (!LoomaSplash.Active || _splash == null || Event.current.type != EventType.Repaint || _gradient == null) return;
            if (_label == null)
                _label = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter,
                    fontStyle=FontStyle.Bold, normal={ textColor=new Color32(22,70,96,255) } };
            GUI.depth = -200;
            var old = GUI.color;
            float alpha = _splash.Visibility;
            float t=Time.unscaledTime-_start;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),_gradient,ScaleMode.StretchToFill);
            float s=Mathf.Min(Screen.width,Screen.height);
            Vector2 pivot=new Vector2(Screen.width*.5f,Screen.height*.43f);
            float radius=s*.82f;
            GUI.color=new Color(.90f,1f,.95f,.34f*alpha);
            GUI.DrawTexture(new Rect(pivot.x-radius*.5f,pivot.y-radius*.5f,radius,radius),_ring);
            radius*=1.22f;
            GUI.color=new Color(.87f,1f,.97f,.19f*alpha);
            GUI.DrawTexture(new Rect(pivot.x-radius*.5f,pivot.y-radius*.5f,radius,radius),_ring);
            float size=s*(.73f+.015f*Mathf.Sin(t*1.4f));
            if (_logo != null)
            {
                GUI.color=new Color(1,1,1,alpha);
                Texture display = _stage != null && _stage.Valid ? (Texture)_stage.Texture : _logo;
                GUI.DrawTexture(new Rect(pivot.x-size*.5f,pivot.y-size*.5f,size,size),display,ScaleMode.ScaleToFit,true);
            }
            _label.fontSize=Mathf.RoundToInt(s*.052f);
            GUI.color=new Color(1,1,1,alpha);
            GUI.Label(new Rect(0,pivot.y+size*.43f,Screen.width,s*.10f),"Stony AI Production",_label);
            GUI.color=old;
        }

        void OnDestroy()
        {
            _stage?.Dispose();
            if (_gradient != null) Destroy(_gradient);
            if (_ring != null) Destroy(_ring);
        }
    }
}
