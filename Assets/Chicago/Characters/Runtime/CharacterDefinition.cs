using UnityEngine;

namespace Chicago.Characters
{
    /// <summary>Who somebody is, whatever they wear: their build, skin, head and hair, and the outfit they are known by.</summary>
    [CreateAssetMenu(menuName = "Chicago/Characters/Character definition", fileName = "NewCharacter")]
    public class CharacterDefinition : ScriptableObject
    {
        public string id, title;
        [Tooltip("Man or Woman")]
        public BodyTypes body = BodyTypes.Man;
        [Range(.8f, 1.2f)] public float height = 1;
        [Range(.8f, 1.4f)] public float girth = 1;
        public Color skin = new(.85f, .66f, .54f), hairColour = new(.18f, .12f, .08f);
        [Header("U012: build and face, 1 = as the figure is")]
        [Range(.85f, 1.15f)] public float shoulders = 1;
        [Range(.9f, 1.1f)] public float legs = 1;
        [Range(.9f, 1.12f)] public float headSize = 1;
        [Range(.8f, 1.25f)] public float jaw = 1;
        [Range(.7f, 1.4f)] public float nose = 1;
        [Range(.7f, 1.4f)] public float noseLength = 1;
        [Range(.7f, 1.4f)] public float ears = 1;
        [Range(-1, 1)] public float brow;
        public ClothingItem baseBody, head, hair, facialHair;
        public OutfitPreset defaultOutfit;
        [Tooltip("The figure's name in Resources/Art/px/people, to compare with what the game draws today. May be empty.")]
        public string shippedSheet;
        public string Title => string.IsNullOrEmpty(title) ? name : title;
    }
}
