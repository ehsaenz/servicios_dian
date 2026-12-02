using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace DIAN.Pos.Servicios.Documentos
{
    /// <summary>
    /// Reúne TODAS las reglas o errores que la DIAN devuelve para un documento. Llegan por dos vías:
    /// <c>ErrorMessage</c> de la respuesta (texto) y los <c>cbc:StatusReason</c> del ApplicationResponse XML
    /// (la DIAN deja ahí las reglas incumplidas, p. ej. "Regla: NSAJ25a, Rechazo: ..."). Si solo se lee una, el ERP
    /// recibe el mensaje genérico "Documento con errores en campos mandatorios." sin saber qué falló.
    /// Devuelve la lista sin vacíos ni duplicados, en el orden en que llegó.
    /// </summary>
    public static class DetalleRechazoDian
    {
        /// <param name="mensajes">Reglas en texto (<c>ErrorMessage</c>).</param>
        /// <param name="reglasXml">Reglas leídas del ApplicationResponse (ver <see cref="ReglasDesdeXml"/>).</param>
        public static List<string> De(IEnumerable<string>? mensajes, IEnumerable<string>? reglasXml = null)
        {
            var lista = new List<string>();
            foreach (var mensaje in mensajes ?? Array.Empty<string>())
            {
                Agregar(lista, mensaje);
            }

            foreach (var regla in reglasXml ?? Array.Empty<string>())
            {
                Agregar(lista, regla);
            }

            return lista;
        }

        /// <summary>Textos de los <c>StatusReason</c> de un ApplicationResponse. Un XML ilegible devuelve lista vacía.</summary>
        public static List<string> ReglasDesdeXml(byte[]? xml)
        {
            if (xml == null || xml.Length == 0) return new List<string>();
            try
            {
                var ajustes = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                using var lector = XmlReader.Create(new MemoryStream(xml), ajustes);
                var doc = XDocument.Load(lector);
                return doc.Descendants()
                    .Where(e => e.Name.LocalName == "StatusReason")
                    .Select(e => e.Value)
                    .ToList();
            }
            catch (Exception ex) when (ex is XmlException or IOException)
            {
                return new List<string>();
            }
        }

        private static void Agregar(List<string> lista, string? texto)
        {
            var limpio = texto?.Trim();
            if (!string.IsNullOrEmpty(limpio) && !lista.Contains(limpio)) lista.Add(limpio);
        }
    }
}
