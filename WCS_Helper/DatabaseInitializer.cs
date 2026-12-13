using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using WCS_Common.Enums;

namespace WCS_Helper
{
    /// <summary>
    /// nan_T 2026-12-13：启动时检查数据库表，按 EF 模型自动补齐缺失的表。
    /// 只建缺失的表（含表索引），不修改已有表结构；数据库不可用时只记录日志，不阻断程序启动。
    /// </summary>
    public static class DatabaseInitializer
    {
        /// <summary>
        /// 检查并自动创建缺失的数据表。程序启动时调用一次。
        /// </summary>
        public static void EnsureTables()
        {
            try
            {
                using var context = new WcsDbContext();

                List<string> modelTables = context.Model.GetEntityTypes()
                    .Select(t => t.GetTableName())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                HashSet<string> existingTables = GetExistingTables(context);
                List<string> missingTables = modelTables
                    .Where(name => !existingTables.Contains(name))
                    .ToList();

                if (missingTables.Count == 0)
                {
                    Console.WriteLine($"[数据库检查] 表结构完整，共 {modelTables.Count} 张表");
                    return;
                }

                Console.WriteLine($"[数据库检查] 缺少表: {string.Join(",", missingTables)}，开始自动建表");

                // EF 按模型生成全部建表脚本，只执行缺失表相关的语句（CREATE TABLE / CREATE INDEX）
                string createScript = context.Database.GenerateCreateScript();
                var createdTables = new List<string>();
                foreach (string statement in SplitStatements(createScript))
                {
                    string tableName = GetStatementTableName(statement);
                    if (tableName == null || !missingTables.Contains(tableName, StringComparer.OrdinalIgnoreCase))
                        continue;

                    context.Database.ExecuteSqlRaw(statement);
                    if (statement.TrimStart().StartsWith("CREATE TABLE", StringComparison.OrdinalIgnoreCase))
                        createdTables.Add(tableName);
                }

                Console.WriteLine($"[数据库检查] 自动建表完成: {string.Join(",", createdTables)}");
                LogHelper.Api(nameof(EnsureTables), $"启动自动建表完成，缺失表: {string.Join(",", createdTables)}");
            }
            catch (Exception ex)
            {
                // 数据库不可用时不阻断启动，交由各业务服务按原有逻辑报错
                Console.WriteLine($"[数据库检查] 失败: {ex.Message}");
                LogHelper.Error(nameof(EnsureTables), nameof(EnsureTables), "启动检查数据库表失败", ex);
            }
        }

        /// <summary>读取当前库已存在的表名，按数据库类型取元数据。</summary>
        private static HashSet<string> GetExistingTables(WcsDbContext context)
        {
            var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string sql = ConfigurationHelper.GetDBType() switch
            {
                DBType.MySql => "SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE()",
                DBType.SqlServer => "SELECT name FROM sys.tables",
                _ => "SELECT tablename FROM pg_tables WHERE schemaname = current_schema()"
            };

            var connection = context.Database.GetDbConnection();
            bool needClose = connection.State != ConnectionState.Open;
            if (needClose)
                context.Database.OpenConnection();

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                        tables.Add(reader.GetString(0));
                }
            }
            finally
            {
                if (needClose)
                    context.Database.CloseConnection();
            }

            return tables;
        }

        /// <summary>按分号拆分 EF 生成的建表脚本。</summary>
        private static IEnumerable<string> SplitStatements(string script)
        {
            if (string.IsNullOrWhiteSpace(script)) yield break;
            foreach (string raw in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string statement = raw.Trim();
                if (statement.Length > 0)
                    yield return statement;
            }
        }

        /// <summary>取出建表/建索引语句对应的表名，非建表建索引语句返回 null。</summary>
        private static string GetStatementTableName(string statement)
        {
            string text = statement.TrimStart();

            if (text.StartsWith("CREATE TABLE", StringComparison.OrdinalIgnoreCase))
            {
                string rest = text.Substring("CREATE TABLE".Length).TrimStart();
                return CleanIdentifier(FirstToken(rest));
            }

            if (text.StartsWith("CREATE INDEX", StringComparison.OrdinalIgnoreCase)
                || text.StartsWith("CREATE UNIQUE INDEX", StringComparison.OrdinalIgnoreCase))
            {
                int onIndex = text.IndexOf(" ON ", StringComparison.OrdinalIgnoreCase);
                if (onIndex < 0) return null;
                return CleanIdentifier(FirstToken(text.Substring(onIndex + 4).TrimStart()));
            }

            return null;
        }

        private static string FirstToken(string text)
        {
            int end = text.IndexOfAny(new[] { ' ', '(', '\t', '\r', '\n' });
            return end < 0 ? text : text.Substring(0, end);
        }

        /// <summary>去掉表名/索引名两侧的引号、反引号、方括号。</summary>
        private static string CleanIdentifier(string name)
        {
            return (name ?? "").Trim().Trim('`', '"', '\'', '[', ']', ' ');
        }
    }
}
