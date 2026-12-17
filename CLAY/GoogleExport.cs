using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;
using Google.Apis.Util.Store;

namespace CLAY {
  public static class GoogleExport {
    // Не записываем токены входа на диск.
    private class NoStorage : IDataStore {
      public Task StoreAsync<T>(string key, T value) => Task.CompletedTask;
      public Task DeleteAsync<T>(string key) => Task.CompletedTask;
      public Task ClearAsync() => Task.CompletedTask;
      public Task<T> GetAsync<T>(string key) => Task.FromResult(default(T));
    }

    public static Spreadsheet MakeBook(double[,] data, List<double[]> answers, List<string> names) {
      int n = data.GetLength(0);
      var rows = new List<RowData>();
      for (int i = 0; i <= n; i++) {
        var cells = new List<CellData>();
        for (int j = 0; j < n + 1 + answers.Count; j++) {
          var value = new ExtendedValue();
          if (i == 0) {
            if (j < n) value.StringValue = "A" + (j + 1);
            else if (j == n) value.StringValue = "B";
            else value.StringValue = "X — " + names[j - n - 1];
          } else
            value.NumberValue = j <= n ? data[i - 1, j] : answers[j - n - 1][i - 1];
          cells.Add(new CellData { UserEnteredValue = value });
        }
        rows.Add(new RowData { Values = cells });
      }

      var sheet = new Sheet {
        Properties = new SheetProperties {
          Title = "Решение СЛАУ",
          GridProperties = new GridProperties {
            RowCount = n + 1,
            ColumnCount = n + 1 + answers.Count,
            FrozenRowCount = 1
          }
        },
        Data = new List<GridData> { new GridData { RowData = rows } }
      };
      return new Spreadsheet {
        Properties = new SpreadsheetProperties { Title = "Лабораторная №6 — СЛАУ" },
        Sheets = new List<Sheet> { sheet }
      };
    }

    public static async Task<string> Save(string path, double[,] data, List<double[]> answers, List<string> names) {
      var secrets = GoogleClientSecrets.FromFile(path).Secrets;
      var user = await GoogleWebAuthorizationBroker.AuthorizeAsync(secrets,                   
          new[] { SheetsService.Scope.DriveFile }, "CLAY", CancellationToken.None, new NoStorage());

      using (var service = new SheetsService(new BaseClientService.Initializer {
        HttpClientInitializer = user,
        ApplicationName = "CLAY"
      })) {
        var request = service.Spreadsheets.Create(MakeBook(data, answers, names));
        var result = await request.ExecuteAsync();
        return result.SpreadsheetUrl;
      }
    }
  }
}
