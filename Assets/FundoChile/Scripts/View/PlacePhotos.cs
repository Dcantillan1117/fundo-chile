// Fotos reales de cada lugar (Wikimedia Commons), guardadas en Resources/Fotos.
// Los autores y licencias también están en CREDITOS-FOTOS.md.
using System.Collections.Generic;
using UnityEngine;

namespace FundoChile.View
{
    public static class PlacePhotos
    {
        public readonly struct Info
        {
            public readonly string Asset, Author, License;
            public Info(string asset, string author, string license) { Asset = asset; Author = author; License = license; }
            public string Credit => "Foto: " + Author + " · " + License + " · Wikimedia Commons";
        }

        static readonly Dictionary<string, Info> Data = new Dictionary<string, Info>
        {
            { "Pozo Almonte", new Info("pozo-almonte", "Corsario CL", "CC BY-SA 4.0") },
            { "Tocopilla", new Info("tocopilla", "Victorddt", "CC BY-SA 3.0") },
            { "Puerto de Arica", new Info("puerto-de-arica", "Jowyto", "CC BY-SA 3.0") },
            { "Copiapó", new Info("copiapo", "Layon Art", "CC BY-SA 3.0") },
            { "Vallenar", new Info("vallenar", "Nelson Pérez", "CC BY-SA 3.0") },
            { "Ovalle", new Info("ovalle", "Tae Sandoval Murgan", "CC BY-SA 2.0") },
            { "Chillán", new Info("chillan", "Cuidro", "CC BY-SA 4.0") },
            { "Los Ángeles", new Info("los-angeles", "Ignaciusvilla", "CC BY-SA 4.0") },
            { "Talca", new Info("talca", "TomasVial", "CC0") },
            { "Puerto de Mejillones", new Info("puerto-de-mejillones", "Victorddt", "CC BY-SA 4.0") },
            { "Temuco", new Info("temuco", "Hector Montero", "CC BY-SA 2.0") },
            { "Valdivia", new Info("valdivia", "Susana Garcia Leygonier", "CC BY-SA 4.0") },
            { "Puerto Montt", new Info("puerto-montt", "Manxuc", "CC BY-SA 4.0") },
            { "Coyhaique", new Info("coyhaique", "Palicp", "Public domain") },
            { "Puerto Natales", new Info("puerto-natales", "ravas51", "CC BY-SA 2.0") },
            { "Punta Arenas", new Info("punta-arenas", "Z thomas", "CC BY-SA 4.0") },
            { "Puerto San Antonio", new Info("puerto-san-antonio", "Sebastián Betancourt", "CC BY 2.0") },
            { "La Serena", new Info("la-serena", "Rjcastillo", "CC BY-SA 4.0") },
            { "Iquique", new Info("iquique", "Paodurang", "CC BY-SA 3.0") },
            { "Antofagasta", new Info("antofagasta", "G.vera", "CC BY-SA 3.0") },
            { "Viña del Mar", new Info("vina-del-mar", "Carlos Figueroa Rojas", "CC BY-SA 4.0") },
            { "Concepción", new Info("concepcion", "Cris.tbl", "CC BY 4.0") },
            { "Valparaíso", new Info("valparaiso", "Deensel", "CC BY 2.0") },
            { "Puerto de Talcahuano", new Info("puerto-de-talcahuano", "Andrés Pacheco", "CC BY-SA 4.0") },
            { "Providencia", new Info("providencia", "Diode", "Public domain") },
            { "Las Condes", new Info("las-condes", "Deensel", "CC BY 2.0") },
        };

        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static bool Has(string place) => place != null && Data.ContainsKey(place);

        public static Texture2D Get(string place, out Info info)
        {
            info = default;
            if (!Has(place)) return null;
            info = Data[place];
            if (!cache.TryGetValue(place, out var tex) || !tex)
            {
                tex = Resources.Load<Texture2D>("Fotos/" + info.Asset);
                cache[place] = tex;
            }
            return tex;
        }
    }
}
