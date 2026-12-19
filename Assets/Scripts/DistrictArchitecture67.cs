// Survey coordinates from the checked-in V677 maps. These are playable inserts,
 // not new buildings in empty streets or a promise that tower scenery has interiors.
internal static partial class BuildingGeometry67
{
    internal static readonly Room[] IslandRefits={
        new Room("西岸巡检站",-246f,-45f,4f,5f,5,0x386C72,1,-0.81f,2),
        new Room("西港主库",-180f,-93.5f,6.5f,8f,6,0x6B7E53,2,-0.1f,2),
        new Room("西港值班楼",-137f,-98f,6.5f,8f,7,0xBB7851,2,-0.1f,2),
        new Room("雷达西侧附楼",-75.5f,201f,4f,5f,8,0x847965,1,1.05f,2),
        new Room("雷达北侧附楼",-66.5f,207f,6.5f,8f,9,0x426F85,2,1.04f,1),
        new Room("北湾机料库",-48f,170.5f,6.5f,8f,10,0x386C72,2,2.34f,2),
        new Room("南线机料库",32.5f,-129.5f,6.5f,8f,11,0x6B7E53,2,-2.13f,2),
        new Room("中央勤务房",27.5f,-109.5f,4f,5f,12,0xBB7851,1,-2.09f,1),
        new Room("北营西营房",123f,197f,6.5f,8f,13,0x847965,2,-0.72f,2),
        new Room("北营后勤楼",149f,211.5f,6.5f,8f,14,0x426F85,2,-0.72f,2),
        new Room("北营器材库",134f,153.5f,4f,5f,15,0x386C72,1,-0.96f,3),
        new Room("南岸西库",137f,-211.5f,4f,5f,16,0x6B7E53,1,-0.63f,2),
        new Room("南岸补给库",151f,-218f,4f,5f,17,0xBB7851,1,-0.5f,2),
        new Room("东线航务楼",176.5f,-134f,6.5f,8f,18,0x847965,2,5.16f,1),
        new Room("南岸航材库",220f,-179f,6.5f,8f,19,0x426F85,2,5.28f,3),
    };
    internal static readonly Room[] CityRefits={
        new Room("西南街区",-178f,-141.5f,6.5f,8f,5,0x386C72,2,0.15f,3),
        new Room("西南服务楼",-115.5f,-122.5f,4f,5f,6,0x6B7E53,1,0.14f,3),
        new Room("奥林匹斯西翼",-86f,-69f,6.5f,8f,7,0xBB7851,2,0.14f,3),
        new Room("奥林匹斯东翼",-41.5f,-58.25f,4f,5f,8,0x847965,1,0.13f,3),
        new Room("克拉南东侧",-65f,62.5f,4f,5f,9,0x426F85,1,2.75f,3),
        new Room("克拉东侧",-38f,95.5f,4f,5f,10,0x386C72,1,2.8f,3),
        new Room("克拉北侧东翼",-6.5f,131.5f,4f,5f,11,0x6B7E53,1,6.6f,3),
        new Room("中央街西楼",-20.5f,-16f,6.5f,8f,12,0xBB7851,2,1.27f,2),
        new Room("中央街北楼",-2.5f,2.5f,4f,5f,13,0x847965,1,1.26f,3),
        new Room("奥林匹斯东街",11.5f,-55.5f,4f,5f,14,0x426F85,1,0.14f,3),
        new Room("奥林匹斯后街",33f,-86.5f,6.5f,8f,15,0x386C72,2,0.15f,3),
        new Room("礼堂西翼",100.5f,-15f,6.5f,8f,16,0x6B7E53,2,0.06f,3),
        new Room("礼堂东翼",130f,-20f,6.5f,8f,17,0xBB7851,2,6.6f,3),
        new Room("礼堂南翼",146f,-58f,6.5f,8f,18,0x847965,2,6.6f,2),
        new Room("艺廊西侧附楼",56.5f,153f,6.5f,8f,19,0x426F85,2,1.71f,2),
        new Room("艺廊西南楼",81.5f,132.5f,4f,5f,20,0x386C72,1,1.71f,3),
        new Room("艺廊南街",91f,116.5f,4f,5f,21,0x6B7E53,1,1.71f,1),
        new Room("艺廊西翼",113f,171.5f,4f,5f,22,0xBB7851,1,6.47f,3),
        new Room("艺廊东翼",142f,137.5f,4f,5f,23,0x847965,1,6.39f,3),
        new Room("东街西翼",210.5f,-17f,4f,5f,24,0x426F85,1,0.15f,3),
        new Room("东街东翼",245f,-19f,6.5f,8f,25,0x386C72,2,6.6f,3),
        new Room("东街北楼",227f,140f,6.5f,8f,26,0x6B7E53,2,-0.04f,2),
        new Room("东南街区",278f,-167.5f,6.5f,8f,27,0xBB7851,2,0.16f,3),
    };
    internal static Room[] DistrictRooms(int map)=>map==0?IslandRefits:CityRefits;
}
