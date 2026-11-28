#if COURTX_QUEST || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CourtX
{
    // Fixed UVs shared by the board, replay and both eyes of the court HUD.
    // The release stage copies the baked resource into the Quest player only.
    sealed class FiveQuestGlyphs
    {
        public struct Glyph
        {
            public int left, top, width, height, advance;
            public Vector2 uvTopLeft, uvBottomRight;
        }

        static FiveQuestGlyphs shared;
        public static FiveQuestGlyphs Shared => shared ?? (shared = new FiveQuestGlyphs());
        public readonly int Size;
        public readonly Texture2D Texture;
        readonly Dictionary<char, Glyph> glyphs;

        public Glyph this[char c] => glyphs.TryGetValue(c, out var glyph) ? glyph : glyphs['?'];

        FiveQuestGlyphs()
        {
            var resource = Resources.Load<TextAsset>("FiveQuestGlyphs");
            byte[] data;
            if (resource) data = resource.bytes;
#if UNITY_EDITOR
            else data = File.ReadAllBytes(Path.Combine(Application.dataPath, "../../Tools/QuestGlyphs/FiveQuestGlyphs.bytes"));
#else
            else throw new InvalidDataException("Missing FiveQuestGlyphs resource in Quest player.");
#endif
            using var reader = new BinaryReader(new MemoryStream(data, false));
            if (reader.ReadUInt32() != 0x31475143) throw new InvalidDataException("Invalid Quest font signature.");
            Size = reader.ReadUInt16();
            int atlasWidth = reader.ReadUInt16(), atlasHeight = reader.ReadUInt16();
            int count = reader.ReadUInt16();
            glyphs = new Dictionary<char, Glyph>(count);
            for (int i = 0; i < count; i++)
            {
                char c = (char)reader.ReadUInt16();
                var g = new Glyph
                {
                    left = reader.ReadInt16(), top = reader.ReadInt16(),
                    width = reader.ReadUInt16(), height = reader.ReadUInt16(), advance = reader.ReadUInt16()
                };
                int x = reader.ReadUInt16(), y = reader.ReadUInt16();
                // The source PNG uses a top-left origin; Unity samples from the bottom left.
                g.uvTopLeft = new Vector2((float)x / atlasWidth, 1f - (float)y / atlasHeight);
                g.uvBottomRight = new Vector2((float)(x + g.width) / atlasWidth, 1f - (float)(y + g.height) / atlasHeight);
                glyphs.Add(c, g);
            }

            var png = reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position));
            Texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "CourtX Quest glyph atlas" };
            if (!ImageConversion.LoadImage(Texture, png, true) || Texture.width != atlasWidth || Texture.height != atlasHeight)
                throw new InvalidDataException("Invalid Quest glyph atlas.");
            Texture.wrapMode = TextureWrapMode.Clamp;
            Texture.filterMode = FilterMode.Trilinear;
            if (resource) Resources.UnloadAsset(resource);
        }
    }
}
#endif
