using System.Collections.Generic;
using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>
    /// Everything there is to wear and everybody who can wear it, by id. The Editor keeps the lists complete (CatalogKeeper), so
    /// a new asset only has to be saved under Assets/Chicago/Characters/Data. Nothing is in a Resources folder: only a scene
    /// that refers to the catalogue brings the wardrobe into a build.
    /// </summary>
    [CreateAssetMenu(menuName = "Chicago/Characters/Wardrobe catalogue", fileName = "Wardrobe")]
    public class WardrobeCatalog : ScriptableObject
    {
        public Shader characterShader, dataShader, shadowShader;
        public List<CharacterDefinition> characters = new();
        public List<ClothingItem> items = new();
        public List<OutfitPreset> outfits = new();

        public ClothingItem Item(string id) => items.Find(i => i != null && i.id == id);
        public OutfitPreset Outfit(string id) => outfits.Find(o => o != null && o.id == id);
        public CharacterDefinition Character(string id) => characters.Find(c => c != null && c.id == id);

        /// <summary>What fits this body in this slot.</summary>
        public List<ClothingItem> For(Slot slot, BodyTypes body) => items.FindAll(i => i != null && i.slot == slot && i.Fits(body));
        public List<OutfitPreset> OutfitsFor(BodyTypes body) => outfits.FindAll(o => o != null && (o.fits & body) != 0);
    }
}
