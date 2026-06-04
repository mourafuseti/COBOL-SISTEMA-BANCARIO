using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FusetiATM
{
    public class CobolBridge
    {
        private readonly string _cobDir;
        private readonly string _cobExe;
        private readonly string _requestFile;
        private readonly string _responseFile;
        private readonly string _dadosDir;

        public CobolBridge(string basePath)
        {
            _cobDir       = Path.Combine(basePath, "cobol");
            _cobExe       = Path.Combine(_cobDir,  "ATM-PROC.exe");
            _dadosDir     = Path.Combine(basePath, "dados");
            _requestFile  = Path.Combine(_dadosDir, "request.dat");
            _responseFile = Path.Combine(_dadosDir, "response.dat");
        }

        public AtmResponse Enviar(AtmRequest req)
        {
            try
            {
                Directory.CreateDirectory(_dadosDir);

                if (!File.Exists(_cobExe))
                {
                    MsgErro($"COBOL nao compilado.\nEsperado: {_cobExe}");
                    return new AtmResponse { Retorno = 9 };
                }

                EscreverRequest(req);

                if (File.Exists(_responseFile))
                    File.Delete(_responseFile);

                ExecutarCobol();

                if (!File.Exists(_responseFile))
                {
                    MsgErro($"COBOL nao gerou resposta.\nVerifique: {_responseFile}");
                    return new AtmResponse { Retorno = 9 };
                }

                return LerResponse();
            }
            catch (Exception ex)
            {
                MsgErro($"Erro na comunicacao com COBOL:\n{ex.Message}");
                return new AtmResponse { Retorno = 9 };
            }
        }

        private void EscreverRequest(AtmRequest req)
        {
            var linha = $"{req.Operacao}" +
                        req.Cartao.PadLeft(16, '0') +
                        req.Senha.PadLeft(4, '0') +
                        ((long)(req.Valor * 100)).ToString().PadLeft(9, '0');
            File.WriteAllText(_requestFile, linha);
        }

        private void ExecutarCobol()
        {
            var cobMain = @"C:\ProgramData\chocolatey\lib\gnucobol\tools\";

            var psi = new ProcessStartInfo
            {
                FileName         = _cobExe,
                WorkingDirectory = _cobDir,
                UseShellExecute  = false,
                CreateNoWindow   = true,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
            };

            // GnuCOBOL precisa dessas variaveis para funcionar
            psi.EnvironmentVariables["COB_CONFIG_DIR"]   = cobMain + "config";
            psi.EnvironmentVariables["COB_COPY_DIR"]     = cobMain + "copy";
            psi.EnvironmentVariables["COB_LIBRARY_PATH"] = cobMain + "extras";
            psi.EnvironmentVariables["PATH"] =
                cobMain + @"bin;" + Environment.GetEnvironmentVariable("PATH");

            using var proc = Process.Start(psi)!;
            var stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit(5000);

            if (!string.IsNullOrWhiteSpace(stderr))
                File.WriteAllText(Path.Combine(_dadosDir, "cobol_error.log"), stderr);
        }

        private AtmResponse LerResponse()
        {
            // Formato: RETORNO|SALDO|NOME|EXT1|EXT2|EXT3
            var data = File.ReadAllText(_responseFile).TrimEnd('\r', '\n');
            var parts = data.Split('|');

            if (parts.Length < 1)
                return new AtmResponse { Retorno = 9 };

            return new AtmResponse
            {
                Retorno = parts.Length > 0 && int.TryParse(parts[0], out var r) ? r : 9,
                Saldo   = parts.Length > 1 ? ParseDecimal(parts[1]) : 0,
                Nome    = parts.Length > 2 ? parts[2].Trim() : "",
                Ext1    = parts.Length > 3 ? parts[3].Trim() : "",
                Ext2    = parts.Length > 4 ? parts[4].Trim() : "",
                Ext3    = parts.Length > 5 ? parts[5].Trim() : "",
            };
        }

        private static decimal ParseDecimal(string s)
        {
            s = s.Trim();
            if (long.TryParse(s, out var v)) return v / 100m;
            return 0m;
        }

        private static void MsgErro(string msg) =>
            MessageBox.Show(msg, "Fuseti ATM - Erro COBOL",
                MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public class AtmRequest
    {
        public int     Operacao { get; set; }
        public string  Cartao   { get; set; } = "";
        public string  Senha    { get; set; } = "";
        public decimal Valor    { get; set; }
    }

    public class AtmResponse
    {
        public int     Retorno { get; set; }
        public decimal Saldo   { get; set; }
        public string  Nome    { get; set; } = "";
        public string  Ext1    { get; set; } = "";
        public string  Ext2    { get; set; } = "";
        public string  Ext3    { get; set; } = "";
    }
}
