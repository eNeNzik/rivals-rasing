#if !RR_BOT
using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
public partial class Rivals {
 // Centre lines shared with Tools/lettering.py. Local +Z looks out of the facade.
 static readonly Dictionary<char,string> marquee=new Dictionary<char,string>(){
  {'A',"0C 40 8C / 28 68"},
  {'B',"00 60 81 85 66 06 / 66 87 8A 6C 0C 00"},
  {'C',"82 70 20 02 0A 2C 6C 8A"},
  {'D',"00 50 81 83 89 8B 6C 0C 00"},
  {'E',"80 00 0C 8C / 06 66"},
  {'F',"80 00 0C / 06 66"},
  {'G',"82 60 20 02 0A 2C 6C 8A 86 56"},
  {'H',"00 0C / 80 8C / 06 86"},
  {'I',"40 4C"},
  {'J',"80 8A 6C 2C 0A 08"},
  {'K',"00 0C / 80 07 / 35 8C"},
  {'L',"00 0C 8C"},
  {'M',"0C 00 47 80 8C"},
  {'N',"0C 00 8C 80"},
  {'O',"20 60 82 8A 6C 2C 0A 02 20"},
  {'P',"0C 00 60 82 85 67 07"},
  {'Q',"20 60 82 89 6C 2C 0A 02 20 / 59 8C"},
  {'R',"0C 00 60 82 84 66 06 / 46 8C"},
  {'S',"82 60 20 02 04 26 66 88 8A 6C 2C 0A"},
  {'T',"00 80 / 40 4C"},
  {'U',"00 0A 2C 6C 8A 80"},
  {'V',"00 4C 80"},
  {'W',"00 2C 45 6C 80"},
  {'X',"00 8C / 80 0C"},
  {'Y',"00 46 80 / 46 4C"},
  {'Z',"00 80 0C 8C"},
  {'0',"20 60 82 8A 6C 2C 0A 02 20 / 0A 82"},
  {'1',"13 40 4C / 1C 7C"},
  {'2',"03 01 20 60 82 84 0C 8C"},
  {'3',"00 80 36 66 88 8A 6C 2C 0A"},
  {'4',"60 07 87 / 60 6C"},
  {'5',"80 00 06 66 88 8A 6C 2C 0A"},
  {'6',"72 50 20 02 0A 2C 6C 8A 88 66 06"},
  {'7',"00 80 2C"},
  {'8',"20 60 82 84 66 26 04 02 20 / 26 08 0A 2C 6C 8A 88 66"},
  {'9',"86 26 04 02 20 60 82 8A 6C 2C 0A"},
  {'+',"06 86 / 42 4A"},
  {'.',"4B 4C"},
  {'-',"16 76"},
  {'/',"80 0C"},
 };
 static void Lettering(Fabric mesh,V midpoint,V face,string line,float size,int material=neon,int paint=0xF8EACA,float bold=.121f){
  V across=V.Cross(face,V.up);
  V pen=midpoint-across*(line.Length-1)*size*.53f;
  foreach(char key in line){
   if(marquee.TryGetValue(key,out string strokes)){
    foreach(string bit in strokes.Split('/')){
     V prev=V.zero;bool drew=false;
     foreach(string point in bit.Trim().Split(' ')){
      if(point.Length<2)continue;
      float x=(point[0]-'0'-4)/12f;
      V here=pen+across*(x*size)+V.up*((6-"0123456789ABC".IndexOf(point[1]))*size/12);
      if(drew){
       V extra=(here-prev).normalized*size*bold*.295f;
       mesh.Beam(material,paint,prev-extra,here+extra,bold*size,bold*size);
      }
      prev=here;drew=true;
     }
    }
   }
   pen+=across*size*1.06f;
  }
 }
}
#endif
