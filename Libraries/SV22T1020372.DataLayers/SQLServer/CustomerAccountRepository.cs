using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020372.DataLayers.Interfaces;
using SV22T1020372.Models.Security;
using System.Security.Cryptography;
using System.Text;

namespace SV22T1020372.DataLayers.SQLServer
{
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthorizeAsync(
            string userName,
            string password)
        {
            using var connection =
                new SqlConnection(_connectionString);

            string sql = @"
                SELECT
                    CustomerID AS UserId,
                    Email AS UserName,
                    CustomerName AS DisplayName,
                    Email,
                    '' AS Photo,
                    '' AS RoleNames
                FROM Customers
                WHERE Email = @Email
                AND Password = @Password
                AND IsLocked = 0";

            var parameters = new
            {
                Email = userName,
                Password = ToMD5(password)
            };

            return await connection
                .QueryFirstOrDefaultAsync<UserAccount>(
                    sql,
                    parameters
                );
        }

        public async Task<bool> ChangePasswordAsync(
            string userName,
            string password)
        {
            using var connection =
                new SqlConnection(_connectionString);

            string sql = @"
                UPDATE Customers
                SET Password = @Password
                WHERE Email = @Email";

            var parameters = new
            {
                Email = userName,
                Password = ToMD5(password)
            };

            return await connection
                .ExecuteAsync(sql, parameters) > 0;
        }

        private string ToMD5(string input)
        {
            using (var md5 = MD5.Create())
            {
                var bytes =
                    md5.ComputeHash(
                        Encoding.UTF8.GetBytes(input));

                var sb = new StringBuilder();

                foreach (var b in bytes)
                    sb.Append(b.ToString("x2"));

                return sb.ToString();
            }
        }
    }
}

