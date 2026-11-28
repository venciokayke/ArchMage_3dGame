using UnityEngine;

public static class GameIcons
{
    static readonly Sprite[] cache=new Sprite[10];
    public static Sprite Get(int type)
    {
        type=Mathf.Abs(type)%cache.Length;if(cache[type]!=null)return cache[type];
        var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
        {
            int a=x-16,b=y-16;float r=Mathf.Sqrt(a*a+b*b);
            bool ink=type==0?(Mathf.Abs(a-b)<2&&r<15)||(Mathf.Abs(a+b)<2&&r<6):
                type==1?(Mathf.Abs(a)<3&&Mathf.Abs(b)<12)||(Mathf.Abs(b)<3&&Mathf.Abs(a)<12):
                type==2?Mathf.Abs(a-b)<3&&r<14:type==3?r>9&&r<12||(Mathf.Abs(a)<2&&b>0&&b<9):
                type==4?Mathf.Abs(r-10)<2||r<4:type==5?Mathf.Abs(a)<11&&b<11&&b>-12&&Mathf.Abs(a)<(b+16)*0.7f:
                type==6?r>7&&r<10&&b<7||Mathf.Abs(a-3)<2&&b>=7&&b<14||r<3:
                type==7?(Mathf.Abs(a-b)<3&&r<14)||(Mathf.Abs(a+b+9)<2&&a<1&&a>-11):
                type==8?(Mathf.Abs(b)<2&&a>-12&&a<10)||(a>0&&a<12&&Mathf.Abs(Mathf.Abs(b)-(11-a))<2):
                (r>10&&r<13&&Mathf.Abs(a-b)>4)||(Mathf.Abs(a)<2&&Mathf.Abs(b)<7)||(Mathf.Abs(b)<2&&Mathf.Abs(a)<7);
            texture.SetPixel(x,y,ink?Color.white:Color.clear);
        }
        texture.Apply();return cache[type]=Sprite.Create(texture,new Rect(0,0,32,32),new Vector2(0.5f,0.5f));
    }
}
