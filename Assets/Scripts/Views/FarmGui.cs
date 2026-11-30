using UnityEngine;

// Shared drawing primitives and coordinates for the farm's immediate-mode UI.
internal sealed class FarmGui
{
    internal GUIStyle Text { get; private set; }
    internal GUIStyle Small { get; private set; }
    internal GUIStyle Title { get; private set; }
    private GUIStyle _button;
    private float _scale;
    private Vector2 _offset;
    private static readonly FarmToolIcons.Kind[] ToolKinds={
        FarmToolIcons.Kind.Hoe,FarmToolIcons.Kind.Seed,FarmToolIcons.Kind.Water,
        FarmToolIcons.Kind.Basket,FarmToolIcons.Kind.Yield,FarmToolIcons.Kind.Growth
    };

    internal void Layout()
    {
        _scale=Mathf.Min(Mathf.Max(1,Screen.width)/1280f,Mathf.Max(1,Screen.height)/721f);
        _offset=new Vector2((Screen.width-1280*_scale)/2,(Screen.height-721*_scale)/2);
    }
    internal Matrix4x4 Matrix => Matrix4x4.TRS(new Vector3(_offset.x,_offset.y,0),Quaternion.identity,Vector3.one*_scale);
    internal Vector2 ScreenToCanvas(Vector2 screen) => new Vector2(
        (screen.x-_offset.x)/_scale,(Screen.height-screen.y-_offset.y)/_scale);

    internal void Styles()
    {
        if(Text!=null)return;
        Text=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true,alignment=TextAnchor.MiddleCenter};
        Text.normal.textColor=new Color32(57,40,24,255);
        Small=new GUIStyle(Text){fontSize=13};
        Title=new GUIStyle(Text){fontSize=20,fontStyle=FontStyle.Bold};
        _button=new GUIStyle(GUI.skin.button){fontSize=14,wordWrap=true};
    }
    internal bool Button(Rect rect,string label) => GUI.Button(rect,label,_button);
    internal static void Fill(Rect rect,Color color)
    {
        var before=GUI.color;
        try { GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture); }
        finally { GUI.color=before; }
    }
    internal static void Board(Rect rect)
    {
        Fill(rect,new Color32(97,62,31,255));
        Fill(new Rect(rect.x+4,rect.y+4,rect.width-8,rect.height-8),new Color32(235,207,153,255));
        Fill(new Rect(rect.x+8,rect.y+8,rect.width-16,3),new Color32(255,232,187,255));
    }
    internal static void Icon(Rect rect,Sprite sprite)
    {
        if(!sprite)return;
        var pixels=sprite.rect;float ratio=pixels.width/pixels.height;
        float width=Mathf.Min(rect.width,rect.height*ratio),height=width/ratio;
        GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-width/2,rect.center.y-height/2,width,height),sprite.texture,
            new Rect(pixels.x/sprite.texture.width,pixels.y/sprite.texture.height,pixels.width/sprite.texture.width,pixels.height/sprite.texture.height));
    }
    internal static Texture2D ToolIcon(PlantTool tool) => FarmToolIcons.Get(ToolKinds[(int)tool]);
}
