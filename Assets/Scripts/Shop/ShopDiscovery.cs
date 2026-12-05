using System.Collections.Generic;

// Discovery follows the displayed ABB, independently of the catalogue's purchase requirements.
public static class ShopDiscovery
{
    public static HashSet<int> GetRevealedIds(NodoABB root, IEnumerable<ShopItem> products)
    {
        var revealed = new HashSet<int>();
        var purchased = new HashSet<int>();
        foreach (ShopItem item in products)
        {
            if (item.NivelActual > 0)
                purchased.Add(item.Id);
            if (item.NivelActual > 0 || item.PrerequisiteId < 0)
                revealed.Add(item.Id);
        }
        RevealNeighbours(root, null, purchased, revealed);
        return revealed;
    }

    private static void RevealNeighbours(NodoABB node, NodoABB parent,
        HashSet<int> purchased, HashSet<int> revealed)
    {
        if (node == null) return;
        if (parent != null && (purchased.Contains(node.info) || purchased.Contains(parent.info)))
        {
            revealed.Add(node.info);
            revealed.Add(parent.info);
        }
        RevealNeighbours(node.hijoIzq, node, purchased, revealed);
        RevealNeighbours(node.hijoDer, node, purchased, revealed);
    }
}
