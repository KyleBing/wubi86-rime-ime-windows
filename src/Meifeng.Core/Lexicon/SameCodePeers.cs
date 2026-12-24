namespace Meifeng.Core.Lexicon;

// 同码词里的一条。权重空列按 0，和排序、造词名次同一套。
public readonly record struct SameCodePeer(string Text, int Weight, DictLexiconHit Hit);

public static class SameCodePeers
{
    // 用户词里同词同码会在保存时被换掉，不算进占位。结果按权重从高到低排好。
    public static List<SameCodePeer> Make(IEnumerable<DictLexiconHit> hits, string replacing)
    {
        var word = replacing.Trim();
        var peers = new List<SameCodePeer>();
        foreach (var hit in hits)
        {
            // 保存时会替换用户词里的同词同码，列表里先拿掉，避免和新词叠在一起
            if (word.Length > 0
                && hit.Entry.Text == word
                && Path.GetFileName(hit.FilePath) == "wubi86_jidian_user.dict.yaml")
                continue;
            peers.Add(new SameCodePeer(hit.Entry.Text, hit.Entry.Weight ?? 0, hit));
        }
        return peers
            .OrderByDescending(p => p.Weight)
            .ThenBy(p => p.Hit.SourceTitle, StringComparer.Ordinal)
            .ThenBy(p => p.Text, StringComparer.Ordinal)
            .ToList();
    }
}
