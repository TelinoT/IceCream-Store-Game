using System;
using System.Collections.Generic;
using UnityEngine;

// Dresses a customer model in one of its outfits as soon as it walks in
public class CustomerOutfit : MonoBehaviour
{
    [Serializable]
    public class Piece
    {
        public Renderer part;
        [Tooltip("Leave empty to not wear this part")]
        public Material material;
    }

    [Serializable]
    public class Outfit
    {
        public Piece[] pieces;
    }

    public Outfit[] outfits;

    // The same model never wears the same outfit twice in a row
    private static readonly Dictionary<string, int> lastWorn = new Dictionary<string, int>();

    private void Awake()
    {
        if (outfits == null || outfits.Length == 0) return;

        int pick = UnityEngine.Random.Range(0, outfits.Length);
        if (outfits.Length > 1 && lastWorn.TryGetValue(name, out int last) && pick == last)
        {
            pick = (pick + UnityEngine.Random.Range(1, outfits.Length)) % outfits.Length;
        }
        lastWorn[name] = pick;
        Wear(pick);
    }

    public void Wear(int index)
    {
        foreach (Piece piece in outfits[index].pieces)
        {
            if (piece.part == null) continue;
            piece.part.gameObject.SetActive(piece.material != null);
            if (piece.material != null) piece.part.sharedMaterial = piece.material;
        }
    }
}
