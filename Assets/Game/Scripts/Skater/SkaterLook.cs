using System;
using UnityEngine;

namespace FlickCity
{
    /// <summary>
    /// The player's skater (body, face, hair, clothes), stance and board. Every field is an
    /// index into one of the lists in <see cref="Wardrobe"/>. Saved in PlayerPrefs as JSON.
    /// </summary>
    [Serializable]
    public class SkaterLook
    {
        // rider
        public int Person = 7;        // Wardrobe.People: 0 builds your own from the fields below, else a real person
        public int Body;              // Wardrobe.Bodies
        public int Height = 1;        // Wardrobe.Heights
        public int Build = 1;         // Wardrobe.Builds
        public int Skin = 2;          // Wardrobe.SkinTones
        public int Eyes;              // Wardrobe.EyeColors
        public int Hair = 2;          // Wardrobe.HairStyles
        public int HairColor = 2;     // Wardrobe.HairColors
        public int FacialHair;        // Wardrobe.FacialHair (male only)
        public int Stance;            // Wardrobe.Stances
        public int Push;              // Wardrobe.PushFeet: 0 the back foot, 1 the front foot (mongo); the same foot in every stance

        // clothes
        public int Headwear = 1;      // Wardrobe.Headwear
        public int HatColor = 14;     // Wardrobe.Colors
        public int Top;               // Wardrobe.Tops
        public int TopColor = 7;
        public int TopAccent;
        public int Bottom;            // Wardrobe.Bottoms
        public int BottomColor = 4;
        public int Shoes;             // Wardrobe.Shoes
        public int ShoeColor;
        public int Sole = 1;          // Wardrobe.Soles
        public int Socks;             // Wardrobe.Colors

        // board
        public int Graphic;           // Wardrobe.Graphics
        public int DeckColor = 13;
        public int DeckColor2;
        public int DeckWidth = 1;     // Wardrobe.DeckWidths
        public int Grip;              // Wardrobe.Grips
        public int GripColor = 3;
        public int Trucks;            // Wardrobe.TruckFinishes
        public int Bushings;          // Wardrobe.BushingColors
        public int Wheels;            // Wardrobe.WheelColors
        public int WheelSize = 1;     // Wardrobe.WheelSizes

        public bool Female => Body == 1;
        public bool Goofy => Stance == 1;
        public bool Mongo => Push == 1;
        /// <summary>Which foot pushes: the right one for a regular rider, the left for goofy (the other way pushing mongo).</summary>
        public bool PushesLeft => Goofy != Mongo;

        const string PrefsKey = "look";

        public static SkaterLook Load()
        {
            var look = new SkaterLook();
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, look); }
                catch (Exception) { look = new SkaterLook(); }
            }
            look.Clamp();
            return look;
        }

        public void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public SkaterLook Clone() => (SkaterLook)MemberwiseClone();

        public bool SameAs(SkaterLook o) => o != null && JsonUtility.ToJson(this) == JsonUtility.ToJson(o);

        /// <summary>Keeps every index inside its list (old saves, lists that got shorter).</summary>
        public void Clamp()
        {
            Person = Fit(Person, Wardrobe.People.Length);
            Body = Fit(Body, Wardrobe.Bodies.Length);
            Height = Fit(Height, Wardrobe.Heights.Length);
            Build = Fit(Build, Wardrobe.Builds.Length);
            Skin = Fit(Skin, Wardrobe.SkinTones.Length);
            Eyes = Fit(Eyes, Wardrobe.EyeColors.Length);
            Hair = Fit(Hair, Wardrobe.HairStyles.Length);
            HairColor = Fit(HairColor, Wardrobe.HairColors.Length);
            FacialHair = Fit(FacialHair, Wardrobe.FacialHair.Length);
            Stance = Fit(Stance, Wardrobe.Stances.Length);
            Push = Fit(Push, Wardrobe.PushFeet.Length);
            Headwear = Fit(Headwear, Wardrobe.Headwear.Length);
            HatColor = Fit(HatColor, Wardrobe.Colors.Length);
            Top = Fit(Top, Wardrobe.Tops.Length);
            TopColor = Fit(TopColor, Wardrobe.Colors.Length);
            TopAccent = Fit(TopAccent, Wardrobe.Colors.Length);
            Bottom = Fit(Bottom, Wardrobe.Bottoms.Length);
            BottomColor = Fit(BottomColor, Wardrobe.Colors.Length);
            Shoes = Fit(Shoes, Wardrobe.Shoes.Length);
            ShoeColor = Fit(ShoeColor, Wardrobe.Colors.Length);
            Sole = Fit(Sole, Wardrobe.Soles.Length);
            Socks = Fit(Socks, Wardrobe.Colors.Length);
            Graphic = Fit(Graphic, Wardrobe.Graphics.Length);
            DeckColor = Fit(DeckColor, Wardrobe.Colors.Length);
            DeckColor2 = Fit(DeckColor2, Wardrobe.Colors.Length);
            DeckWidth = Fit(DeckWidth, Wardrobe.DeckWidths.Length);
            Grip = Fit(Grip, Wardrobe.Grips.Length);
            GripColor = Fit(GripColor, Wardrobe.Colors.Length);
            Trucks = Fit(Trucks, Wardrobe.TruckFinishes.Length);
            Bushings = Fit(Bushings, Wardrobe.BushingColors.Length);
            Wheels = Fit(Wheels, Wardrobe.WheelColors.Length);
            WheelSize = Fit(WheelSize, Wardrobe.WheelSizes.Length);
        }

        static int Fit(int i, int count) => Mathf.Clamp(i, 0, count - 1);

        /// <summary>A random skater and board. The stance stays as it was: that's how the player rides.</summary>
        public void Randomize()
        {
            int R(int n) => UnityEngine.Random.Range(0, n);
            if (Person > 0) Person = 1 + R(Wardrobe.People.Length - 1);   // another real person, or a new own build
            Body = R(2);
            Height = R(Wardrobe.Heights.Length);
            Build = R(Wardrobe.Builds.Length);
            Skin = R(Wardrobe.SkinTones.Length);
            Eyes = R(Wardrobe.EyeColors.Length);
            Hair = R(Wardrobe.HairStyles.Length);
            // mostly natural hair colours
            HairColor = UnityEngine.Random.value < 0.85f ? R(Wardrobe.NaturalHairColors) : R(Wardrobe.HairColors.Length);
            FacialHair = Body == 0 && UnityEngine.Random.value < 0.4f ? 1 + R(Wardrobe.FacialHair.Length - 1) : 0;
            Headwear = R(Wardrobe.Headwear.Length);
            HatColor = R(Wardrobe.Colors.Length);
            Top = R(Wardrobe.Tops.Length);
            TopColor = R(Wardrobe.Colors.Length);
            TopAccent = R(Wardrobe.Colors.Length);
            Bottom = R(Wardrobe.Bottoms.Length);
            BottomColor = R(Wardrobe.Colors.Length);
            Shoes = R(Wardrobe.Shoes.Length);
            ShoeColor = R(Wardrobe.Colors.Length);
            Sole = R(Wardrobe.Soles.Length);
            Socks = UnityEngine.Random.value < 0.6f ? 0 : R(Wardrobe.Colors.Length);
            Graphic = R(Wardrobe.Graphics.Length);
            DeckColor = R(Wardrobe.Colors.Length);
            DeckColor2 = R(Wardrobe.Colors.Length);
            DeckWidth = R(Wardrobe.DeckWidths.Length);
            Grip = R(Wardrobe.Grips.Length);
            GripColor = R(Wardrobe.Colors.Length);
            Trucks = R(Wardrobe.TruckFinishes.Length);
            Bushings = R(Wardrobe.BushingColors.Length);
            Wheels = R(Wardrobe.WheelColors.Length);
            WheelSize = R(Wardrobe.WheelSizes.Length);
        }
    }

    /// <summary>Everything a skater can wear or ride, with the names the menu shows.</summary>
    public static class Wardrobe
    {
        public struct Swatch
        {
            public string Name;
            public Color Color;
            public float Gloss, Metallic;

            public Swatch(string name, float r, float g, float b, float gloss = 0.3f, float metallic = 0f)
            {
                Name = name;
                Color = new Color(r, g, b);
                Gloss = gloss;
                Metallic = metallic;
            }
        }

        /// <summary>0 builds your own; the rest are HumanBody.People, by what they wear.</summary>
        public static readonly string[] People =
        {
            "Build your own", "Jacket & cargos", "Black tee & jeans", "Hoodie & shorts", "Grey tee & jeans",
            "Blue tee & jeans", "Grey hoodie", "Track jacket", "Denim jacket", "Green tee & jeans",
        };

        public static readonly string[] Bodies = { "Male", "Female" };
        public static readonly string[] Heights = { "Short", "Average", "Tall" };
        public static readonly float[] HeightScale = { 0.95f, 1f, 1.05f };
        public static readonly string[] Builds = { "Slim", "Average", "Strong" };
        public static readonly float[] BuildScale = { 0.9f, 1f, 1.1f };
        public static readonly string[] Stances = { "Regular", "Goofy" };
        public static readonly string[] PushFeet = { "Back foot", "Front foot (mongo)" };

        public static readonly Swatch[] SkinTones =
        {
            new Swatch("Porcelain", 0.96f, 0.83f, 0.74f),
            new Swatch("Fair", 0.93f, 0.75f, 0.63f),
            new Swatch("Light", 0.87f, 0.67f, 0.52f),
            new Swatch("Medium", 0.78f, 0.57f, 0.41f),
            new Swatch("Olive", 0.69f, 0.51f, 0.35f),
            new Swatch("Tan", 0.59f, 0.41f, 0.27f),
            new Swatch("Brown", 0.45f, 0.30f, 0.20f),
            new Swatch("Deep", 0.31f, 0.20f, 0.13f),
        };

        public static readonly Swatch[] EyeColors =
        {
            new Swatch("Brown", 0.32f, 0.19f, 0.10f),
            new Swatch("Hazel", 0.46f, 0.36f, 0.18f),
            new Swatch("Green", 0.29f, 0.47f, 0.27f),
            new Swatch("Blue", 0.30f, 0.50f, 0.74f),
            new Swatch("Grey", 0.50f, 0.54f, 0.57f),
            new Swatch("Dark", 0.13f, 0.08f, 0.06f),
        };

        public static readonly string[] HairStyles = { "Bald", "Buzz Cut", "Short", "Shaggy", "Long", "Ponytail", "Bun", "Curly" };

        public const int NaturalHairColors = 8;
        public static readonly Swatch[] HairColors =
        {
            new Swatch("Black", 0.05f, 0.045f, 0.04f),
            new Swatch("Dark Brown", 0.16f, 0.10f, 0.065f),
            new Swatch("Brown", 0.31f, 0.19f, 0.10f),
            new Swatch("Light Brown", 0.50f, 0.35f, 0.20f),
            new Swatch("Blonde", 0.80f, 0.66f, 0.40f),
            new Swatch("Platinum", 0.90f, 0.86f, 0.76f),
            new Swatch("Ginger", 0.66f, 0.29f, 0.11f),
            new Swatch("Grey", 0.60f, 0.60f, 0.60f),
            new Swatch("Blue", 0.20f, 0.36f, 0.80f),
            new Swatch("Pink", 0.90f, 0.42f, 0.64f),
            new Swatch("Green", 0.26f, 0.64f, 0.36f),
        };

        public static readonly string[] FacialHair = { "None", "Stubble", "Beard", "Moustache" };

        public static readonly string[] Headwear = { "None", "Beanie", "Pom Beanie", "Cap", "Cap Backwards", "Helmet" };
        public static readonly string[] Tops = { "Hoodie", "T-Shirt", "Striped Tee", "Long Sleeve", "Tank Top" };
        public static readonly string[] Bottoms = { "Jeans", "Baggy Jeans", "Slim Pants", "Shorts" };
        public static readonly string[] Shoes = { "Low Vulc", "Puffy", "High-Top" };

        public static readonly Swatch[] Soles =
        {
            new Swatch("White", 0.92f, 0.91f, 0.87f),
            new Swatch("Gum", 0.66f, 0.42f, 0.20f),
            new Swatch("Black", 0.09f, 0.09f, 0.10f),
        };

        /// <summary>Clothes, hats, shoes, socks, deck paint and coloured grip all pick from these.</summary>
        public static readonly Swatch[] Colors =
        {
            new Swatch("White", 0.90f, 0.90f, 0.88f),
            new Swatch("Grey", 0.55f, 0.56f, 0.57f),
            new Swatch("Charcoal", 0.22f, 0.23f, 0.25f),
            new Swatch("Black", 0.07f, 0.07f, 0.08f),
            new Swatch("Navy", 0.12f, 0.16f, 0.30f),
            new Swatch("Denim", 0.23f, 0.33f, 0.51f),
            new Swatch("Sky Blue", 0.45f, 0.65f, 0.85f),
            new Swatch("Teal", 0.13f, 0.55f, 0.52f),
            new Swatch("Forest", 0.16f, 0.36f, 0.22f),
            new Swatch("Olive", 0.40f, 0.42f, 0.22f),
            new Swatch("Khaki", 0.70f, 0.62f, 0.45f),
            new Swatch("Brown", 0.42f, 0.28f, 0.17f),
            new Swatch("Maroon", 0.45f, 0.10f, 0.14f),
            new Swatch("Red", 0.80f, 0.16f, 0.16f),
            new Swatch("Orange", 0.93f, 0.46f, 0.16f),
            new Swatch("Mustard", 0.86f, 0.66f, 0.16f),
            new Swatch("Pink", 0.92f, 0.56f, 0.66f),
            new Swatch("Purple", 0.42f, 0.26f, 0.60f),
            new Swatch("Lime", 0.56f, 0.80f, 0.26f),
        };

        public static readonly string[] Graphics = { "Solid", "Fade", "Stripes", "Checker", "Split", "Logo", "Natural Wood", "Chevron" };
        public static readonly string[] DeckWidths = { "7.75\"", "8.0\"", "8.25\"", "8.5\"" };
        public static readonly float[] DeckWidthMetres = { 0.197f, 0.203f, 0.210f, 0.216f };
        public static readonly string[] Grips = { "Black", "Clear", "Coloured", "Stripe Cut" };

        public static readonly Swatch[] TruckFinishes =
        {
            new Swatch("Silver", 0.74f, 0.75f, 0.78f, 0.6f, 0.85f),
            new Swatch("Black", 0.10f, 0.10f, 0.11f, 0.45f, 0.2f),
            new Swatch("Gold", 0.86f, 0.68f, 0.32f, 0.6f, 0.9f),
            new Swatch("Red", 0.68f, 0.12f, 0.12f, 0.5f, 0.25f),
            new Swatch("Blue", 0.16f, 0.30f, 0.70f, 0.5f, 0.25f),
            new Swatch("Raw", 0.48f, 0.48f, 0.50f, 0.35f, 0.8f),
        };

        public static readonly Swatch[] BushingColors =
        {
            new Swatch("Yellow", 0.95f, 0.72f, 0.16f),
            new Swatch("Red", 0.80f, 0.15f, 0.14f),
            new Swatch("Black", 0.08f, 0.08f, 0.09f),
            new Swatch("White", 0.90f, 0.90f, 0.86f),
            new Swatch("Blue", 0.20f, 0.40f, 0.85f),
            new Swatch("Green", 0.25f, 0.70f, 0.35f),
        };

        public static readonly Swatch[] WheelColors =
        {
            new Swatch("White", 0.95f, 0.94f, 0.88f, 0.45f),
            new Swatch("Natural", 0.93f, 0.86f, 0.68f, 0.45f),
            new Swatch("Black", 0.10f, 0.10f, 0.11f, 0.4f),
            new Swatch("Red", 0.82f, 0.16f, 0.16f, 0.45f),
            new Swatch("Blue", 0.20f, 0.42f, 0.85f, 0.45f),
            new Swatch("Yellow", 0.95f, 0.80f, 0.20f, 0.45f),
            new Swatch("Green", 0.30f, 0.75f, 0.40f, 0.45f),
            new Swatch("Pink", 0.95f, 0.55f, 0.70f, 0.45f),
            new Swatch("Purple", 0.50f, 0.30f, 0.75f, 0.45f),
        };

        public static readonly string[] WheelSizes = { "52 mm", "54 mm", "56 mm", "58 mm", "60 mm" };
        public static readonly float[] WheelRadius = { 0.026f, 0.027f, 0.028f, 0.029f, 0.030f };
    }
}
