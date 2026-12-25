using System.IO;
public static class ReforgePartFolders
{
    public static string PathFor(string folder,string name)
    {
        string category;
        if(name.StartsWith("界面_art_"))category="UI/Art";
        else if(name.StartsWith("界面_evidence_"))category="UI/Evidence";
        else if(name=="简洁探索界面")category="UI/HUD";
        else if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^界面_(collection|name|newgame|pause|settings)_"))category="UI/System";
        else if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^界面_(dialogue|hint|identity|journal|map|memoryrestore|memoryscene|restore|roadclue|roadmap|secret|timeline)_"))category="UI/Story";
        else if(name.StartsWith("界面_"))category="UI/Puzzles";
        else if(name.StartsWith("路口_"))category="Routes";
        else if(name=="重绘主角"||name=="同行驿使"||name=="庖厨甲"||name=="庖厨乙")category="Characters";
        else category="Environment";
        return folder+"/"+category+"/"+name+".prefab";
    }
    public static bool IsArchived(string chapter,string name)
    {
        switch(chapter+"/"+name)
        {
            case "Level1/界面_banquet_0": return true;
            case "Level1/界面_drums_0": return true;
            case "Level1/界面_gods_0": return true;
            case "Level1/界面_identity_0": return true;
            case "Level1/界面_memoryrestore_0": return true;
            case "Level1/界面_memoryscene_0": return true;
            case "Level1/界面_memoryscene_1": return true;
            case "Level1/界面_memoryscene_2": return true;
            case "Level1/界面_roadclue_0": return true;
            case "Level1/界面_roadmap_0": return true;
            case "Level1/界面_rubbing_0": return true;
            case "Level1/界面_seats_0": return true;
            case "Level1/界面_smoke_0": return true;
            case "Level1/界面_stars_0": return true;
            case "Level1/界面_stars_1": return true;
            case "Level1/界面_stars_2": return true;
            case "Level1/界面_stars_3": return true;
            case "Level1/界面_timeline_0": return true;
            case "Level1/界面_vase_0": return true;
            case "Level1/界面_vessels_0": return true;
            case "Level2/界面_cows_0": return true;
            case "Level2/界面_gods_0": return true;
            case "Level2/界面_identity_0": return true;
            case "Level2/界面_memoryrestore_0": return true;
            case "Level2/界面_memoryscene_0": return true;
            case "Level2/界面_memoryscene_1": return true;
            case "Level2/界面_memoryscene_2": return true;
            case "Level2/界面_roadclue_0": return true;
            case "Level2/界面_roadmap_0": return true;
            case "Level2/界面_stars_0": return true;
            case "Level2/界面_stars_1": return true;
            case "Level2/界面_stars_2": return true;
            case "Level2/界面_stars_3": return true;
            case "Level2/界面_timeline_0": return true;
            case "Level2/界面_water_0": return true;
            case "Level3/界面_banquet_0": return true;
            case "Level3/界面_cows_0": return true;
            case "Level3/界面_drums_0": return true;
            case "Level3/界面_gods_0": return true;
            case "Level3/界面_identity_0": return true;
            case "Level3/界面_memoryrestore_0": return true;
            case "Level3/界面_memoryscene_0": return true;
            case "Level3/界面_memoryscene_1": return true;
            case "Level3/界面_memoryscene_2": return true;
            case "Level3/界面_rubbing_0": return true;
            case "Level3/界面_seats_0": return true;
            case "Level3/界面_smoke_0": return true;
            case "Level3/界面_stars_0": return true;
            case "Level3/界面_stars_1": return true;
            case "Level3/界面_stars_2": return true;
            case "Level3/界面_stars_3": return true;
            case "Level3/界面_timeline_0": return true;
            case "Level3/界面_vase_0": return true;
            case "Level3/界面_vessels_0": return true;
            case "Level3/界面_water_0": return true;
            default:return false;
        }
    }
}
