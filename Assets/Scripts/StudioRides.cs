using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Stable vehicle ids are shared by both maps. Strip has no patrol boat
    // and therefore its fourth in-game entry must still use the flight profile.
    [System.Serializable] sealed class StudioRide {
        public int key;
        public int first=100,second=100,crew=100,refresh=100,cooling=100,body=100;
        public bool Original=>first==100&&second==100&&crew==100&&refresh==100&&cooling==100&&body==100;
        public bool Valid=>key>=0&&key<=5&&first>=10&&first<=300&&second>=10&&second<=300&&
            crew>=10&&crew<=300&&refresh>=25&&refresh<=250&&cooling>=25&&cooling<=300&&body>=25&&body<=300;
    }
    bool labVehicle;
    int labType,savedRigIndex;
    static int LabVehicleKey(int id)=>IsBike(id)?5:IsWing(id)?4:id;
    static StudioRide RideRule(StudioRules s,int kind){
        for(int j=0;j<s.rides.Count;j++)if(s.rides[j].key==LabVehicleKey(kind))return s.rides[j];
        return null;
    }
    void SetVehicleTable(Rig r){
        if(!Applied)return;
        var edit=RideRule(profile.rules,r.type);
        if(edit==null)return;
        r.mainScale=edit.first*.01f;r.altScale=edit.second*.01f;r.auxScale=edit.crew*.01f;
        r.reloadScale=edit.refresh*.01f;r.coolScale=edit.cooling*.01f;
        r.hp=r.max=r.max*(edit.body*.01f);
    }
    string LabModelTitle=>labVehicle?vehicles[labType]:gearType[labItem];
    void ChooseLabModel(bool vehicle,int n){
        CompleteGesture();CloseLabModel();
        labVehicle=vehicle;
        if(vehicle)labType=n;else labItem=n;
        ModelInLab();StudioMotion(0);
    }
    void EquipmentTabs(float x,float sy){
        if(LabButton("单兵",x+11,sy+9,88,28,!labVehicle)&&labVehicle)ChooseLabModel(false,labItem);
        if(LabButton("载具",x+103,sy+9,88,28,labVehicle)&&!labVehicle)ChooseLabModel(true,labType);
        int count=labVehicle?vehicles.Length:FirearmCount,columns=2;
        for(int j=0;j<count;j++){
            float u=x+11+j%columns*92,v=sy+44+j/columns*(labVehicle?48:26);
            bool current=(labVehicle?labType:labItem)==j;
            string title=labVehicle?vehicles[j].Substring(vehicles[j].IndexOf(' ')+1):marks[j];
            if(LabButton(title,u,v,88,labVehicle?42:23,current,font:title.Length>10?11:labVehicle?13:14))
                ChooseLabModel(labVehicle,j);
        }
    }
    void VehicleInspector(){
        float x=InspectorX+22;
        LabPicker(vehicles[labType],163);
        int slot=LabVehicleKey(labType);
        var v=RideRule(working,labType);bool fresh=v==null;
        if(fresh)v=new StudioRide{key=slot};
        string a=slot==4?"机炮伤害":slot==2?"火箭弹伤害":"火炮伤害";
        string b=slot==2?"陶氏导弹伤害":slot==4?"制导导弹伤害":"机枪伤害";
        string c=slot==4?"炸弹伤害":slot==3?"迫击炮伤害":slot==2?"机炮 / TV 弹":"榴弹伤害";
        v.first=LabSlider(40,a,v.first,10,300,5,229);
        v.second=LabSlider(41,b,v.second,10,300,5,287);
        if(slot!=0)v.crew=LabSlider(42,c,v.crew,10,300,5,345);
        
        v.refresh=LabSlider(43,"装填间隔",v.refresh,25,250,5,403);
        v.cooling=LabSlider(44,"散热速度",v.cooling,25,300,5,461);
        int hp=RoundToInt(armor[labType]*(working.endurance*.01f)*(v.body*.01f));
        v.body=LabSlider(45,"单车型耐久",v.body,25,300,5,519,hp+"    /    "+v.body+"%");
        if(fresh&&!v.Original)working.rides.Add(v);
        if(!fresh&&v.Original)working.rides.Remove(v);
        
        if(LabButton("重置当前载具",x,594,283,31,false,false,!v.Original))
            EditRules("重置载具",()=>working.rides.Remove(v));
    }
}
