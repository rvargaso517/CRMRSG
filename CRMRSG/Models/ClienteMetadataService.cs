using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Hosting;
using CRMRSG.EntityFramework;
using Dapper;
using Newtonsoft.Json;

namespace CRMRSG.Models
{
    public class ClienteMetadataDTO
    {
        public int id_cliente { get; set; }
        public decimal? ganancia_estimada { get; set; }
        public string periodo_tiempo { get; set; }
        public string tipo_trabajo { get; set; }
        public string descripcion_trabajo { get; set; }
        public string logo_url { get; set; }
    }

    public static class ClienteMetadataService
    {
        private static bool _columnsChecked = false;
        private static readonly object _fileLock = new object();

        private static string GetJsonFilePath()
        {
            string appData = HostingEnvironment.MapPath("~/App_Data");
            if (string.IsNullOrEmpty(appData))
            {
                appData = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
            }
            if (!Directory.Exists(appData))
            {
                Directory.CreateDirectory(appData);
            }
            return Path.Combine(appData, "clientes_metadata.json");
        }

        private static Dictionary<int, ClienteMetadataDTO> LoadFromJson()
        {
            lock (_fileLock)
            {
                try
                {
                    string path = GetJsonFilePath();
                    if (File.Exists(path))
                    {
                        string json = File.ReadAllText(path);
                        var list = JsonConvert.DeserializeObject<List<ClienteMetadataDTO>>(json);
                        if (list != null)
                        {
                            return list.ToDictionary(x => x.id_cliente, x => x);
                        }
                    }
                }
                catch { }
                return new Dictionary<int, ClienteMetadataDTO>();
            }
        }

        private static void SaveToJson(Dictionary<int, ClienteMetadataDTO> dict)
        {
            lock (_fileLock)
            {
                try
                {
                    string path = GetJsonFilePath();
                    string json = JsonConvert.SerializeObject(dict.Values.ToList(), Formatting.Indented);
                    File.WriteAllText(path, json);
                }
                catch { }
            }
        }

        public static void EnsureColumns(IDbConnection db)
        {
            if (_columnsChecked) return;
            try
            {
                string[] columnDefs = new string[]
                {
                    "ganancia_estimada DECIMAL(18,2) NULL",
                    "periodo_tiempo VARCHAR(100) NULL",
                    "tipo_trabajo VARCHAR(150) NULL",
                    "descripcion_trabajo TEXT NULL",
                    "logo_url VARCHAR(255) NULL"
                };

                foreach (var def in columnDefs)
                {
                    string colName = def.Split(' ')[0];
                    try
                    {
                        using (var cmd = db.CreateCommand())
                        {
                            cmd.CommandText = $"SELECT {colName} FROM clientes LIMIT 1;";
                            cmd.ExecuteNonQuery();
                        }
                    }
                    catch
                    {
                        try
                        {
                            using (var cmd = db.CreateCommand())
                            {
                                cmd.CommandText = $"ALTER TABLE clientes ADD COLUMN {def};";
                                cmd.ExecuteNonQuery();
                            }
                        }
                        catch { }
                    }
                }
                _columnsChecked = true;
            }
            catch
            {
                _columnsChecked = true;
            }
        }

        public static void SaveMetadata(int idCliente, decimal? ganancia, string periodo, string tipoTrabajo, string descTrabajo, string logoUrl)
        {
            if (idCliente <= 0) return;

            // 1. Guardar en JSON (persistente sin importar restricciones de base de datos)
            var dict = LoadFromJson();
            var meta = new ClienteMetadataDTO
            {
                id_cliente = idCliente,
                ganancia_estimada = ganancia,
                periodo_tiempo = periodo,
                tipo_trabajo = tipoTrabajo,
                descripcion_trabajo = descTrabajo,
                logo_url = logoUrl
            };
            dict[idCliente] = meta;
            SaveToJson(dict);

            // 2. Intentar guardar en base de datos si las columnas existen
            try
            {
                using (var db = DbConnectionFactory.GetConnection())
                {
                    EnsureColumns(db);
                    string sql = @"UPDATE clientes 
                                   SET ganancia_estimada = @ganancia,
                                       periodo_tiempo = @periodo,
                                       tipo_trabajo = @tipo,
                                       descripcion_trabajo = @desc,
                                       logo_url = @logo
                                   WHERE id_cliente = @id";
                    db.Execute(sql, new {
                        ganancia = ganancia,
                        periodo = periodo,
                        tipo = tipoTrabajo,
                        desc = descTrabajo,
                        logo = logoUrl,
                        id = idCliente
                    });
                }
            }
            catch { }
        }

        public static void Enrich(cliente c)
        {
            if (c == null) return;
            var dict = LoadFromJson();
            if (dict.TryGetValue(c.id_cliente, out var meta))
            {
                if (!c.ganancia_estimada.HasValue && meta.ganancia_estimada.HasValue)
                    c.ganancia_estimada = meta.ganancia_estimada;

                if (string.IsNullOrEmpty(c.periodo_tiempo) && !string.IsNullOrEmpty(meta.periodo_tiempo))
                    c.periodo_tiempo = meta.periodo_tiempo;

                if (string.IsNullOrEmpty(c.tipo_trabajo) && !string.IsNullOrEmpty(meta.tipo_trabajo))
                    c.tipo_trabajo = meta.tipo_trabajo;

                if (string.IsNullOrEmpty(c.descripcion_trabajo) && !string.IsNullOrEmpty(meta.descripcion_trabajo))
                    c.descripcion_trabajo = meta.descripcion_trabajo;

                if (string.IsNullOrEmpty(c.logo_url) && !string.IsNullOrEmpty(meta.logo_url))
                    c.logo_url = meta.logo_url;
            }
        }

        public static void EnrichList(IEnumerable<cliente> list)
        {
            if (list == null) return;
            var dict = LoadFromJson();
            foreach (var c in list)
            {
                if (dict.TryGetValue(c.id_cliente, out var meta))
                {
                    if (!c.ganancia_estimada.HasValue && meta.ganancia_estimada.HasValue)
                        c.ganancia_estimada = meta.ganancia_estimada;

                    if (string.IsNullOrEmpty(c.periodo_tiempo) && !string.IsNullOrEmpty(meta.periodo_tiempo))
                        c.periodo_tiempo = meta.periodo_tiempo;

                    if (string.IsNullOrEmpty(c.tipo_trabajo) && !string.IsNullOrEmpty(meta.tipo_trabajo))
                        c.tipo_trabajo = meta.tipo_trabajo;

                    if (string.IsNullOrEmpty(c.descripcion_trabajo) && !string.IsNullOrEmpty(meta.descripcion_trabajo))
                        c.descripcion_trabajo = meta.descripcion_trabajo;

                    if (string.IsNullOrEmpty(c.logo_url) && !string.IsNullOrEmpty(meta.logo_url))
                        c.logo_url = meta.logo_url;
                }
            }
        }

        public static List<ClienteMetadataDTO> GetAllMetadata()
        {
            return LoadFromJson().Values.ToList();
        }
    }
}
