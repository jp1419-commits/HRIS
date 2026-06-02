using HRIS.Model;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace HRIS.Data
{
    public class VideoGameRepository
    {
        private readonly VideoGameDbContext _context;

        public VideoGameRepository(VideoGameDbContext context)
        {
            _context = context;
        }

        // Helper to initialize and open the connection
        private async Task<DbCommand> CreateCommandAsync(string spName, params SqlParameter[] parameters)
        {
            var connection = _context.Database.GetDbConnection() ?? throw new InvalidOperationException("Database connection is null.");
            var command = connection.CreateCommand();
            command.CommandText = spName ?? throw new ArgumentNullException(nameof(spName));
            command.CommandType = CommandType.StoredProcedure;

            if (parameters != null && parameters.Length > 0)
                command.Parameters.AddRange(parameters);

            if (command.Connection == null)
                throw new InvalidOperationException("Command does not have an associated connection.");

            if (command.Connection.State != ConnectionState.Open)
                await command.Connection.OpenAsync();

            return command;
        }

        // GET: Execute Stored Procedure
        public async Task<object?> GetByIdAsync(int id)
        {
            using var command = await CreateCommandAsync("MD.GetVideoGames", new SqlParameter("@VideoGameID", id));
            using var reader = await command.ExecuteReaderAsync();

            if (reader == null)
                return null;

            if (!await reader.ReadAsync())
                return null;

            return Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, reader.GetValue);
        }

        // POST: Execute Insert Stored Procedure
        public async Task AddAsync(VideoGame game)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC MD.InsertGameSP @Title={game.Title}, @DevId={game.DeveloperId}"
            );
        }

        // DELETE: Execute Delete Stored Procedure
        public async Task DeleteAsync(int id)
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC MD.DeleteGameSP @ID={id}"
            );
        }
    }
}