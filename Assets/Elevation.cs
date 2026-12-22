#if !RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
public partial class Rivals {
 static readonly int[] walls={0xE4CEAA,0xF5E5C1,0xB6CEC4,0xE6B495,0xEFD9B5,0xD4DBD4,0xDB9B78,0xEBDBCF};
 static readonly int[] blinds={0x34504A,0x456071,0x6E4645,0x4F5145};
 static readonly int[] canvasTone={0xCD4C33,0x27675F,0xDFAD51,0x346388};
 static void Elevation(BlockFace d,Fabric shell,Fabric trim,Fabric bits){
  int alt=d.number,kind=(int)d.style;
  bool villa=d.style==Form.Chalet||d.style==Form.Cottage;
  bool glass=d.style==Form.Sky||d.style==Form.Expo;
  float w=d.W,l=d.D,fw=w*.5f,fl=l*.5f,h=d.Height,bay=d.Bay;
  int render=walls[(kind+alt*5)%walls.Length];
  int roof=alt==0?0xB15A3E:alt==1?0x814433:0x424D5B;
  int frame=glass?0x78949C:d.Office?0xD8D2C5:0xEEE2CC;
  int metal=alt==0?0x465356:0x34434A;
  int blind=blinds[(kind+alt)%4],sunshade=canvasTone[alt];
  if(d.Office)render=glass?0x88AEC0:0xCEC6B7;
  if(d.Works)render=alt%2==0?0xA5B1B0:0x7C8B92;
  if(d.style==Form.Market)render=0xD3BAA3;
  // Continuous plinth below the local grade on all four sides.
  shell.Slab(quay,0x979088,0,-2.41f,0,w+.257f,5.40f,l+.257f);
  shell.Slab(lime,frame,0,h+.137f,0,w+.523f,.274f,l+.51f);
  for(int i=0;i<4;i++){
   var q=Q.Euler(0,90*i,0);
   float wide=i%2==0?w:l,z=i%2==0?fl:fw;
   V n=q*V.forward,right=q*V.right;
   bool front=i==0,rear=i==2;
   bool shops=d.Commerce&&front;
   int cols=Max(3,RoundToInt(wide/(d.Works?5.9f:glass?2.23f:3.33f)));
   float dx=wide/cols;
   void Box(Fabric f,int mat,int c,float x,float y,float dep,float a,float b,float depth){
    f.Box(mat,c,q*new V(x,y,z+dep),new V(a,b,depth),q);
   }
   int m=d.Works?16:glass?12:d.style==Form.Marble?13:d.style==Form.Arcade?11:villa?14:d.style==Form.LoftGarden?15:10;
   if(alt==2&&(m==10||m==14))m=17;
   int start=front&&(shops||d.Office||d.Works)?1:0;
   if(d.floors>start)shell.Plane(m,render,n*z+V.up*(h+start*bay)*.5f,-right*wide,V.up*(h-start*bay),cols,d.floors-start,i+alt*4);
   if(start==1){
    int baseMat=d.Works?industrialSheet:quay;
    int baseTint=d.Works?0xB5BAB8:frame;
    shell.Plane(baseMat,baseTint,n*z+V.up*bay*.5f,-right*wide,V.up*bay,wide,bay);
   }
   float r=wide*.5f;
   if(front&&d.Works){
    for(int j=-1;j<=1;j++){
     float x=j*wide*.283f;
     Box(shell,alloy,0x424B4D,x,2.01f,.13f,5.06f,3.785f,.399f);
     Box(shell,industrialSheet,0x788E94,x,1.97f,.354f,4.65f,3.56f,.084f);
     Box(trim,shopGlass,0x103041,x,2.02f,.413f,4.14f,.54f,.087f);
     for(int a=-2;a<=2;a++)Box(bits,alloy,0xBDC4BC,x+.83f*a,2.04f,.46f,.076f,.61f,.124f);
     for(int s=-1;s<=1;s+=2)for(int k=0;k<5;k++)Box(trim,alloy,k%2==1?0x1B2123:0xFAC63B,x+s*2.53f,.39f+.224f*k,.39f,.242f,.225f,.211f);
    }
   }else if(front){
    float store=shops||d.Office?wide-1.88f:1.97f;
    int panels=shops||d.Office?RoundToInt(store/1.17f):2;
    float pw=store/panels;
    Box(shell,lime,0xDFD3BB,0,1.53f,.159f,store+.428f,2.897f,.36f);
    if(shops||d.Office){
     int room=d.Office||d.style==Form.Inn?8:d.style==Form.Market?0:d.style==Form.LoftGarden?12:alt==0?4:alt==1?12:0;
     shell.Plane(portalGlass,0xffffff,n*(z+.446f)+V.up*1.491f,-right*store,V.up*2.45f,store/4.928f,1,room);
     for(int s=-1;s<=1;s+=2)
      Box(trim,alloy,metal,.973f*s,1.336f,.49f,.087f,2.149f,.099f);
    }else{
     Box(shell,alloy,alt==1?0x364E51:0x75533F,0,1.491f,.379f,store,2.45f,.14f);
     for(int side=-1;side<=1;side+=2){
      Box(shell,shopGlass,0x253F4E,side*.48f,1.797f,.451f,.693f,1.262f,.055f);
      Box(bits,alloy,metal,side*.48f,.763f,.45f,.671f,.362f,.055f);
      Box(bits,alloy,frame,side*.48f,.763f,.487f,.615f,.319f,.044f);
     }
    }
    Box(trim,alloy,metal,0,2.31f,.471f,store,.078f,.092f);
    for(int j=0;j<=panels;j++)Box(trim,alloy,metal,j*pw-store*.5f,1.51f,.467f,.075f,2.505f,.131f);
    for(int s=-1;s<=1;s+=2){
     Box(bits,alloy,0xDDDACC,.194f*s,1.34f,.568f,.042f,.533f,.047f);
     Box(bits,alloy,metal,s*(r-.47f),2.28f,.251f,.139f,.334f,.315f);
     Box(bits,neon,0xFFDA8B,s*(r-.47f),2.073f,.384f,.191f,.092f,.184f);
    }
    int steps=shops?2:3;
    float stair=Min(store+.76f,wide-.26f);
    for(int j=0;j<steps;j++)Box(trim,quay,0xD1C6AC,0,.176f-j*.143f,.69f+j*.351f,stair+j*.087f,.192f,.475f);
    if(shops){
     int awnings=d.style==Form.Market?2:3;
     float sw=store/awnings;
     for(int j=0;j<awnings;j++){
      float x=(j+.5f)*sw-store*.5f;
      if(d.style==Form.Market||j!=1&&d.style==Form.Inn)continue;
      Q a=Q.Euler(14,0,0);
      trim.Box(weatherboard,sunshade,new V(x,2.975f,z+.957f),new V(sw-.257f,.125f,1.827f),a);
      Box(trim,0,sunshade,x,2.713f,1.825f,sw-.258f,.219f,.08f);
      for(int s=-1;s<=1;s+=2){
       float sx=x+s*(sw*.5f-.254f);
       bits.Beam(alloy,metal,new V(sx,2.407f,z+.26f),new V(sx,2.745f,z+1.79f),.039f,.043f);
      }
     }
    }else{
     float porch=d.Office?wide*.63f:3.68f;
     Box(shell,alloy,metal,0,3.014f,.812f,porch,.223f,1.75f);
     Box(trim,neon,0xFFE4B6,0,2.88f,1.413f,porch-.297f,.07f,.075f);
    }
   }
   if(alt==0||!glass)for(int s=-1;s<=1;s+=2)Box(trim,lime,frame,s*(r-.197f),h*.5f,.078f,.4f,h,.233f);
   Box(trim,alloy,metal,r-.713f,h*.5f,.137f,.099f,h,.112f);
   if(!glass&&!d.Works){
    for(int j=1;j<d.floors;j++){
     if(alt==1&&j%2!=0&&j>1)continue;
     Box(trim,lime,frame,0,bay*j+.13f,.084f,wide+.215f,j==1?.236f:.139f,.25f);
    }
   }
   if(glass){
    for(int k=0;k<=cols;k+=2)
     Box(trim,alloy,frame,-r+k*dx,h*.5f,.117f,.139f,h,.404f);
    for(int a=1;a<d.floors;a+=4)
     Box(shell,alloy,0xA4B7B6,0,a*bay,.061f,wide+.38f,.328f,.286f);
   }else if(d.Works){
    for(int k=0;k<=cols;k++)
     Box(trim,alloy,0x515E64,-r+k*dx,h*.5f,.096f,.211f,h,.306f);
    Box(shell,alloy,alt==0?0xA44538:0xD08D34,0,h-.33f,.147f,wide+.34f,.515f,.384f);
   }else{
    for(int floor=start;floor<d.floors;floor++)for(int col=0;col<cols;col++){
     if(shops&&(floor==1||floor==d.floors-1&&d.style==Form.Inn))continue;
     float x=(col+.5f)*dx-r,y=(floor+.522f)*bay;
     float a=dx*(m==11?.45f:.54f),b=bay*(m==11?.656f:.57f);
     if(front&&floor==0&&Abs(x)<1.68f)continue;
     if(front||rear||villa){
      Box(bits,quay,0xDDD2B9,x,y-b*.51f,.171f,a+.256f,.104f,.379f);
      if(villa||d.style==Form.Arcade&&floor>0){
       for(int s=-1;s<=1;s+=2){
        float sx=x+s*(.5f*a+.236f);
        Box(trim,weatherboard,blind,sx,y,.074f,.381f,b+.087f,.136f);
        for(int line=-1;line<=1;line+=2)Box(bits,0,metal,sx,y+line*b*.35f,.153f,.34f,.054f,.055f);
       }
      }
     }
     bool balcony=floor>0&&!d.Office&&(front||rear)&&(col+alt)%3==0&&(!villa||floor==1);
     if(balcony){
      float baseY=y-bay*.403f,span=dx*.859f;
      Box(shell,lime,frame,x,baseY,.578f,span,.184f,1.34f);
      Box(trim,alloy,metal,x,baseY+1.08f,1.197f,span,.094f,.085f);
      Box(trim,alloy,metal,x,baseY+.23f,1.196f,span,.07f,.077f);
      bool modern=d.style==Form.Balcony||d.style==Form.LoftGarden;
      if(modern)Box(trim,shopGlass,0x567783,x,baseY+.61f,1.168f,span-.104f,.814f,.026f);
      else for(int bar=-4;bar<=4;bar++)Box(bits,alloy,metal,x+span*bar*.1f,baseY+.626f,1.212f,.041f,.832f,.04f);
      for(int s=-1;s<=1;s+=2){
       Box(trim,alloy,metal,x+span*s*.48f,baseY+.56f,1.198f,.068f,1.051f,.074f);
       Box(bits,alloy,metal,x+span*s*.48f,baseY+1.08f,.632f,.076f,.074f,1.181f);
       Box(bits,alloy,metal,x+span*s*.48f,baseY+.59f,.684f,.058f,1,.059f);
      }
     }
     if((front||rear)&&floor>0&&(floor*5+col*11+alt)%7==2&&!d.Office){
      float sill=balcony?y-bay*.16f:y-b*.41f;
      float depth=balcony?1.372f:.282f;
      Box(bits,clay,0xB26443,x,sill,depth,1.32f,.261f,.279f);
      for(int j=-2;j<=2;j++){
       Box(bits,0,j%2==0?0x537531:0x415E29,x+j*.245f,sill+.189f,depth,.273f,.224f,.244f);
       Box(bits,0,alt==0?0xF5D589:0xBE4152,x+j*.253f,sill+.32f,depth+.069f,.148f,.124f,.123f);
      }
     }
    }
   }
  }
  if(d.Sloped){
   float pitch=villa?3.21f:2.81f;
   float x=fw+.56f,z=fl+.58f,rise=h+.158f;
   float ridge=w*(d.style==Form.Cottage?.491f:.299f);
   for(int s=-1;s<=1;s+=2){
    V eave=new V(x*s,rise,z*s);
    V top=new V(ridge*s,rise+pitch,0);
    V tip=new V(-ridge*s,rise+pitch,0);
    shell.Quad(tileRoof,roof,eave,top,new V(-x*s,rise,z*s),tip,x*2,z);
    shell.Quad(tileRoof,roof,new V(x*s,rise,-z*s),top,eave,tip,z*2,x,0,true);
    trim.Beam(clay,roof,eave,top,.176f,.187f);
    trim.Beam(clay,roof,top,new V(x*s,rise,-z*s),.178f,.188f);
    trim.Slab(alloy,metal,0,rise,z*s,x*2,.139f,.154f);
    trim.Slab(weatherboard,0x674C3B,x*s,rise,0,.148f,.177f,z*2);
    if(villa){
     for(int k=-6;k<=6;k++)
      bits.Slab(weatherboard,0x764D33,k*(w/13),h-.14f,z*s*.966f,.114f,.18f,.611f);
    }
   }
   trim.Slab(clay,roof,0,rise+pitch,0,ridge*2+.247f,.184f,.227f);
   float cx=alt==1?-w*.268f:w*.268f;
   shell.Slab(clay,0xC59A76,cx,h+1.84f,.73f,.92f,3.6f,.767f);
   trim.Slab(lime,frame,cx,h+3.68f,.73f,1.11f,.203f,.993f);
   bits.Slab(alloy,metal,cx,h+3.91f,.73f,.361f,.342f,.35f);
  }else{
   shell.Slab(quay,0x636961,0,h+.317f,0,w-.36f,.137f,l-.36f);
   for(int s=-1;s<=1;s+=2){
    shell.Slab(alloy,frame,0,h+.503f,s*fl,w+.25f,.531f,.23f);
    shell.Slab(alloy,frame,s*fw,h+.503f,0,.244f,.516f,l+.263f);
   }
   if(glass)shell.Slab(industrialSheet,0xB8C5CD,0,h+1.517f,0,w*.534f,2.47f,l*.57f);
   if(d.style==Form.Sky&&d.floors>=9){
    shell.Slab(alloy,0x56636B,0,h+5.781f,0,.255f,8.91f,.255f);
    trim.Slab(neon,0xFE4331,0,h+10.33f,0,.315f,.34f,.315f);
    for(int s=-1;s<=1;s+=2)
     trim.Beam(alloy,metal,new V(3*s,h+1,2*s),V.up*(h+7),.081f,.082f);
   }
   for(int i=0;i<(d.Works?5:3);i++){
    V p=new V(w*(.21f-.161f*i),h+1.126f,-l*.297f);
    trim.Box(industrialSheet,0xB8C2C5,p,new V(1.89f,1.678f,2.9f),Q.identity);
    bits.Box(alloy,metal,p+V.up*.896f,new V(1.312f,.213f,1.24f),Q.identity);
    for(int j=-3;j<=3;j++)bits.Box(alloy,0xC3CCCF,p+new V(0,1.012f,j*.166f),new V(1.292f,.041f,.039f),Q.identity);
   }
  }
 }
}
#endif
