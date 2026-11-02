using System;
using System.Linq;

/// <summary>Unique support assignment with backtracking, including restricted item masks.</summary>
public static class MansionSpawnPlan
{
    public static int[] Create(int[] masks, string[] ids, MansionPuzzleState.Item[] items, string previous, Random random)
    {
        if(masks==null || ids==null || items==null || random==null || masks.Length!=ids.Length || ids.Distinct().Count()!=ids.Length)
            throw new ArgumentException("Unique point identifiers and matching masks required");
        var selected=new int[items.Length];var used=new bool[masks.Length];int[] fallback=null;
        bool Search(int depth)
        {
            if(depth==items.Length)
            {
                if(string.Join("|",selected.Select(i=>ids[i]))!=previous)return true;
                fallback=(int[])selected.Clone();return false;
            }
            var candidates=Enumerable.Range(0,masks.Length).Where(i=>!used[i] && (masks[i]&(1<<(int)items[depth]))!=0).ToArray();
            for(int i=candidates.Length-1;i>0;i--) { int j=random.Next(i+1);(candidates[i],candidates[j])=(candidates[j],candidates[i]); }
            foreach(int point in candidates)
            {
                selected[depth]=point;used[point]=true;
                if(Search(depth+1))return true;
                used[point]=false;
            }
            return false;
        }
        return Search(0)?(int[])selected.Clone():fallback;
    }
}
