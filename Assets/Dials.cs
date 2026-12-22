using UnityEngine;
using static UnityEngine.Mathf;
public partial class Rivals{
 RenderTexture frame; Material dials;
 Vector2 pointer;
 bool clicking,draw; Vector2 previousPointer;
 void Quad(float x,float y,float w,float h,Color c,Texture tex){
  if(!draw)return;
  dials.mainTexture=tex?tex:Texture2D.whiteTexture;dials.SetFloat("_Font",0);dials.SetPass(0);
  GL.Begin(GL.QUADS);GL.Color(c);
  Vertex(new Vector2(0,1),x,y);Vertex(Vector2.one,x+w,y);Vertex(Vector2.right,x+w,y+h);Vertex(Vector2.zero,x,y+h);
  GL.End();
 }
 void Vertex(Vector2 uv,float x,float y){GL.TexCoord2(uv.x,uv.y);GL.Vertex3(x,y,0);}
 void TextLine(float x,float y,float w,float h,string text,int size,Color c,bool bold,TextAnchor align,bool italic=false){
  if(!draw)return;
  var face=italic?heavy:this.face;var style=bold||italic?FontStyle.Bold:FontStyle.Normal;
  face.RequestCharactersInTexture(text,size,style);
  float len=0;
  foreach(char ch in text){if(face.GetCharacterInfo(ch,out var g,size,style))len+=g.advance;}
  float slant=italic?.197f:0;float k=Min(1,w/Max(1,len+size*slant));
  if(align==TextAnchor.MiddleCenter)x+=(w-len*k)/2;
  if(align==TextAnchor.MiddleRight)x+=w-len*k;
  float baseline=y+h*.5f+size*.35f*k;
  dials.mainTexture=face.material.mainTexture;dials.SetFloat("_Font",1);dials.SetPass(0);
  GL.Begin(GL.QUADS);GL.Color(c);
  foreach(char ch in text){
   if(!face.GetCharacterInfo(ch,out var g,size,style))continue;
   float a=x+g.minX*k,b=x+g.maxX*k,top=baseline-g.maxY*k,bot=baseline-g.minY*k;
   float p=g.maxY*k*slant,q=g.minY*k*slant;Vertex(g.uvTopLeft,a+p,top);Vertex(g.uvTopRight,b+p,top);Vertex(g.uvBottomRight,b+q,bot);Vertex(g.uvBottomLeft,a+q,bot);
   x+=g.advance*k;
  }GL.End();
 }
 void PaintScreen(Camera camera){
#if !RR_BOT
  if(grading&&grading.enabled)return;
#endif
  PaintOverlay(camera);
 }
 void PaintOverlay(Camera camera){
  if(camera!=cam||testing&& !frame)return;
  if(!face)InitUI();
  float sx=cam.pixelWidth/1600f, sy=cam.pixelHeight/900f,scale=Min(sx,sy);
  float w=800*sx/scale,h=450*sy/scale;
  GL.PushMatrix();GL.LoadPixelMatrix(800-w,800+w,450+h,450-h);
  hoverNext=default;draw=true;DrawUI();draw=false;EndHover();GL.PopMatrix();
  if(plateInk&&face)plateInk.mainTexture=face.material.mainTexture;
 }
 void Clicks(){
  if(testing)return;
  float z=Min(Screen.width/1600f,Screen.height/900f);
  var at=new Vector2(800+(Input.mousePosition.x-Screen.width*.5f)/z,450+(Screen.height*.5f-Input.mousePosition.y)/z);
  SamplePointer(at,Input.GetMouseButton(0),Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
 }
 void SamplePointer(Vector2 at,bool held,bool pressed,bool released){
  // Focus decides which card to preview. Never invalidate the mouse
  // position just because keyboard navigation moved that focus.
  if(pressed||released||held||(at-previousPointer).sqrMagnitude>.01f)atlasKeys=false;
  previousPointer=pointer=at;down=held;
  if(pressed){
   pressStart=pointer;
   if(mapOpen)BeginMapPress();
  }
  if(!released)return;
  if(naming||!driving||settings||paused||racing||finished||mapOpen||wrecked||online||netPage>0){
   clicking=true;DrawUI();clicking=false;
  }
  mapPressed=-1;
 }
 void OnDestroy(){
#if !RR_BOT
  ReleaseFloor();ReleaseBeams();headlights.Dispose();runningBulbs.Dispose();
#endif
  SaveClaim();CloseLink();Camera.onPostRender-=PaintScreen;if(plateInk)Destroy(plateInk);}
}
