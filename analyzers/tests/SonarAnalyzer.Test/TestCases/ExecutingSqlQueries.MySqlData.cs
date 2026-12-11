using Dapper;
using MySql.Data.MySqlClient;

// https://github.com/SonarSource/sonar-dotnet/issues/9602
class Repro_9602
{
    public void ConstantQuery(MySqlConnection db, bool onlyEnabled)
    {
        string query = "SELECT id FROM users";
        if(onlyEnabled)
            query += " WHERE enabled = 1";
        string query2 = $"SELECT id FROM users {(onlyEnabled ? "WHERE enabled = 1" : "")}";

        db.Query<int>(query);                                                               // Compliant
        db.Query<int>(query2);                                                              // Compliant
        db.Query<int>($"SELECT id FROM users {(onlyEnabled ? "WHERE enabled = 1" : "")}");  // Compliant
    }

    public void RuntimeClause(MySqlConnection db, string clause)
    {
        db.Query<int>("SELECT id FROM users" + clause); // Noncompliant
    }
}
