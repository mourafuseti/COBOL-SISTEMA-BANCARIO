using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using SysPath = System.IO.Path;
using Rect    = System.Windows.Shapes.Rectangle;
using Ellip   = System.Windows.Shapes.Ellipse;

namespace FusetiATM
{
    public partial class MainWindow : Window
    {
        private string _estado = "cartao";
        private string _input  = "";
        private string _cartao = "";
        private string _nome   = "";
        private decimal _saldo = 0;

        private readonly CobolBridge _cobol;
        private readonly DispatcherTimer _clock = new();
        private readonly string _basePath;

        public MainWindow()
        {
            InitializeComponent();
            try
            {
                // Sobe da pasta bin/Release/net10.0-windows até ATM-CS
                _basePath = SysPath.GetFullPath(
                    SysPath.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                    "..", "..", ".."));
                _cobol = new CobolBridge(_basePath);
                IniciarRelogio();
                TelaCartao();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao iniciar:\n{ex.Message}\n\nBasePath: {_basePath}",
                    "Fuseti ATM - Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void IniciarRelogio()
        {
            _clock.Interval = TimeSpan.FromSeconds(1);
            _clock.Tick += (_, _) =>
            {
                TxtClock.Text = DateTime.Now.ToString("HH:mm");
                TxtDate.Text  = DateTime.Now.ToString("dd/MM/yyyy");
            };
            _clock.Start();
            TxtClock.Text = DateTime.Now.ToString("HH:mm");
            TxtDate.Text  = DateTime.Now.ToString("dd/MM/yyyy");
        }

        private void Key_Click(object sender, RoutedEventArgs e)
        {
            var tag = ((Button)sender).Tag?.ToString() ?? "";
            switch (_estado)
            {
                case "cartao": HandleCartao(tag); break;
                case "senha":  HandleSenha(tag);  break;
                case "menu":   HandleMenu(tag);   break;
                case "saque":  HandleSaque(tag);  break;
            }
        }

        void HandleCartao(string v)
        {
            if (v == "DEL")         _input = _input.Length > 0 ? _input[..^1] : "";
            else if (v == "CANCEL") _input = "";
            else if (v == "OK")     { if (_input.Length == 16) { _cartao = _input; TelaSenha(); return; } }
            else if (_input.Length < 16) _input += v;
            AtualizarCardDisplay();
        }

        void HandleSenha(string v)
        {
            if (v == "DEL")         _input = _input.Length > 0 ? _input[..^1] : "";
            else if (v == "CANCEL") { TelaCartao(); return; }
            else if (v == "OK")
            {
                if (_input.Length == 4)
                {
                    var senha = _input;
                    TelaProcessando("Verificando autenticidade...", () =>
                    {
                        var rsp = _cobol.Enviar(new AtmRequest
                            { Operacao = 1, Cartao = _cartao, Senha = senha });
                        switch (rsp.Retorno)
                        {
                            case 0: _nome = rsp.Nome; _saldo = rsp.Saldo; TelaMenu(); break;
                            case 2: TelaErroSenha(); break;
                            case 3: TelaBloqueado(); break;
                            default:
                                MessageBox.Show(
                                    $"Erro de comunicacao com back-end COBOL.\nRetorno: {rsp.Retorno}\n\nVerifique se ATM-PROC.exe foi compilado.",
                                    "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                                TelaCartao();
                                break;
                        }
                    });
                    return;
                }
            }
            else if (_input.Length < 4) _input += v;
            AtualizarSenhaDisplay();
        }

        void HandleMenu(string v)
        {
            switch (v)
            {
                case "1": TelaProcessando("Consultando saldo...",  TelaSaldo);   break;
                case "2": TelaSaque(); break;
                case "3": TelaProcessando("Buscando extrato...",   TelaExtrato); break;
            }
        }

        void HandleSaque(string v)
        {
            if (v == "DEL")         _input = _input.Length > 0 ? _input[..^1] : "";
            else if (v == "CANCEL") { TelaMenu(); return; }
            else if (v == "OK")
            {
                if (long.TryParse(_input, out var cents) && cents > 0)
                {
                    var valor = cents / 100m;
                    TelaProcessando("Processando saque...", () =>
                    {
                        var rsp = _cobol.Enviar(new AtmRequest
                            { Operacao = 3, Cartao = _cartao, Valor = valor });
                        switch (rsp.Retorno)
                        {
                            case 0: _saldo = rsp.Saldo; TelaSaqueOk(valor); break;
                            case 4: TelaSaqueNeg("Saldo insuficiente."); break;
                            case 5: TelaSaqueNeg("Acima do limite diario."); break;
                            default: TelaSaqueNeg("Operacao nao autorizada."); break;
                        }
                    });
                    return;
                }
            }
            else if (_input.Length < 8) _input += v;
            AtualizarValorDisplay();
        }

        // ── Helpers de tela ──
        void SetScreen(string titulo, Action<StackPanel> build)
        {
            TxtScreenTitle.Text = titulo;
            ScreenContent.Children.Clear();
            EsconderRecibo();
            build(ScreenContent);
        }

        void AtualizarCardDisplay()
        {
            var p = _input.PadRight(16, '_');
            var fmt = $"{p[..4]}  {p[4..8]}  {p[8..12]}  {p[12..16]}";
            foreach (UIElement c in ScreenContent.Children)
                if (c is Border b && b.Child is TextBlock { Name: "CardDisplay" } t)
                { t.Text = fmt; break; }
        }

        void AtualizarSenhaDisplay()
        {
            foreach (UIElement c in ScreenContent.Children)
                if (c is Border b && b.Child is TextBlock { Name: "PinDisplay" } t)
                { t.Text = new string('*', _input.Length).PadRight(4, 'o'); break; }
        }

        void AtualizarValorDisplay()
        {
            var cents = long.TryParse(_input, out var v) ? v : 0;
            foreach (UIElement c in ScreenContent.Children)
                if (c is Border b && b.Child is TextBlock { Name: "ValorDisplay" } t)
                { t.Text = $"R$ {(cents / 100m):N2}"; break; }
        }

        // ── Ações ──
        void SetActions(Action<StackPanel> build)
        {
            ActionArea.Children.Clear();
            build(ActionArea);
        }

        Button MakeBtn(string label, string style, Action click)
        {
            var b = new Button { Content = label, Height = 40, Margin = new Thickness(0,0,0,6),
                                 Style = (Style)FindResource(style) };
            b.Click += (_, _) => click();
            return b;
        }

        void ActNumerico()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = true;
            SetActions(a =>
            {
                a.Children.Add(MakeBtn("X  Cancelar",  "BtnCancel", () => HandleCartao("CANCEL")));
                a.Children.Add(MakeBtn("OK Confirmar", "BtnOk",     () => HandleCartao("OK")));
            });
        }
        void ActSenha()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = true;
            SetActions(a =>
            {
                a.Children.Add(MakeBtn("X  Cancelar",  "BtnCancel", () => HandleSenha("CANCEL")));
                a.Children.Add(MakeBtn("OK Confirmar", "BtnOk",     () => HandleSenha("OK")));
            });
        }
        void ActSaque()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = true;
            SetActions(a =>
            {
                a.Children.Add(MakeBtn("X  Cancelar",  "BtnCancel", () => HandleSaque("CANCEL")));
                a.Children.Add(MakeBtn("OK Confirmar", "BtnOk",     () => HandleSaque("OK")));
            });
        }
        void ActMenu()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = false;
            SetActions(a => a.Children.Add(MakeBtn("Encerrar Sessao", "BtnDanger", TelaConfSair)));
        }
        void ActVoltar()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = false;
            SetActions(a => a.Children.Add(MakeBtn("<- Voltar ao Menu", "BtnCancel", TelaMenu)));
        }
        void ActProc()
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = false;
            ActionArea.Children.Clear();
        }
        void ActSimNao(Action sim, Action nao)
        {
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = false;
            SetActions(a =>
            {
                a.Children.Add(MakeBtn("X  Nao", "BtnCancel", nao));
                a.Children.Add(MakeBtn("OK Sim", "BtnOk",     sim));
            });
        }

        // ── TELAS ──
        void TelaCartao()
        {
            _estado = "cartao"; _input = "";
            SetScreen("BEM-VINDO", p =>
            {
                p.Children.Add(Txt("Fuseti Banco", "#EC7000", 16, FontWeights.ExtraBold, center: true));
                p.Children.Add(Txt("Atendimento 24 horas", "#555", 11, center: true, margin: new Thickness(0,2,0,20)));
                p.Children.Add(Txt("Numero do cartao:", "#bbb", 13));
                p.Children.Add(CardBox("CardDisplay", "_ _ _ _  _ _ _ _  _ _ _ _  _ _ _ _"));
                p.Children.Add(Txt("Teste: 4111111111111111  senha: 1234", "#3a3a3a", 10, center: true, margin: new Thickness(0,8,0,0)));
            });
            SetActions(a =>
            {
                a.Children.Add(MakeBtn("X  Limpar",    "BtnCancel", () => HandleCartao("CANCEL")));
                a.Children.Add(MakeBtn("OK Confirmar", "BtnOk",     () => HandleCartao("OK")));
            });
            foreach (var c in NumPad.Children) if (c is Button b) b.IsEnabled = true;
        }

        void TelaSenha()
        {
            _estado = "senha"; _input = "";
            SetScreen("SENHA", p =>
            {
                p.Children.Add(Txt("Digite sua senha de 4 digitos:", "#bbb", 13, center: true, margin: new Thickness(0,0,0,22)));
                p.Children.Add(CardBox("PinDisplay", "oooo", fontSize: 22));
                p.Children.Add(Txt("Conexao segura", "#333", 11, center: true, margin: new Thickness(0,14,0,0)));
            });
            ActSenha();
        }

        void TelaProcessando(string msg, Action depois)
        {
            SetScreen("PROCESSANDO", p =>
            {
                p.HorizontalAlignment = HorizontalAlignment.Center;
                p.Children.Add(Spinner());
                p.Children.Add(Txt(msg, "#888", 13, center: true, margin: new Thickness(0,16,0,0)));
            });
            ActProc();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            t.Tick += (_, _) => { t.Stop(); depois(); };
            t.Start();
        }

        void TelaMenu()
        {
            _estado = "menu";
            EsconderRecibo();
            SetScreen("MENU PRINCIPAL", p =>
            {
                p.Children.Add(AccBox("Titular", _nome, margin: new Thickness(0,0,0,16)));
                p.Children.Add(Txt("O que deseja fazer?", "#888", 12, margin: new Thickness(0,0,0,10)));
                p.Children.Add(MenuOpt("1", "Consultar Saldo",  "Ver saldo disponivel",   () => HandleMenu("1")));
                p.Children.Add(MenuOpt("2", "Saque",            "Retirar dinheiro",        () => HandleMenu("2")));
                p.Children.Add(MenuOpt("3", "Extrato",          "Ultimas transacoes",      () => HandleMenu("3")));
            });
            ActMenu();
        }

        void TelaSaldo()
        {
            _estado = "res";
            var rsp = _cobol.Enviar(new AtmRequest { Operacao = 2, Cartao = _cartao });
            if (rsp.Retorno == 0) _saldo = rsp.Saldo;
            SetScreen("SALDO", p =>
            {
                p.Children.Add(AccBox("Titular", _nome));
                p.Children.Add(Txt("Saldo disponivel:", "#666", 12, center: true, margin: new Thickness(0,18,0,0)));
                p.Children.Add(Txt($"R$ {_saldo:N2}", "#00e676", 30, FontWeights.ExtraBold, center: true, margin: new Thickness(0,6,0,8)));
                p.Children.Add(Txt("Consulta realizada com sucesso", "#00e676", 12, center: true));
            });
            ActVoltar();
        }

        void TelaSaque()
        {
            _estado = "saque"; _input = "";
            SetScreen("SAQUE", p =>
            {
                p.Children.Add(AccBox("Saldo disponivel", $"R$ {_saldo:N2}", valColor: "#00e676", margin: new Thickness(0,0,0,12)));
                p.Children.Add(Txt("Valor do saque:", "#bbb", 13, margin: new Thickness(0,0,0,6)));
                p.Children.Add(CardBox("ValorDisplay", "R$ 0,00", fontSize: 20));
                p.Children.Add(Txt("Use o teclado ao lado ->", "#3a3a3a", 10, center: true, margin: new Thickness(0,6,0,0)));
            });
            ActSaque();
        }

        void TelaSaqueOk(decimal valor)
        {
            _estado = "res";
            SetScreen("SAQUE APROVADO", p =>
            {
                p.Children.Add(Txt("Operacao Aprovada", "#00e676", 15, FontWeights.Bold, margin: new Thickness(0,0,0,14)));
                p.Children.Add(AccBox("Valor sacado", $"R$ {valor:N2}", valColor: "#EC7000", valSize: 22));
                p.Children.Add(AccBox("Novo saldo",   $"R$ {_saldo:N2}", margin: new Thickness(0,8,0,14)));
                p.Children.Add(Txt("Retire o dinheiro na gaveta abaixo", "#EC7000", 11, FontWeights.Bold, center: true));
            });
            ActVoltar();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            t.Tick += (_, _) => { t.Stop(); DispensarCedulas(valor); };
            t.Start();
        }

        void TelaSaqueNeg(string motivo)
        {
            _estado = "res";
            SetScreen("SAQUE NAO AUTORIZADO", p =>
            {
                p.Children.Add(Txt("Operacao Negada", "#ff4444", 15, FontWeights.Bold, margin: new Thickness(0,0,0,14)));
                p.Children.Add(AccBox("Motivo", motivo, valColor: "#ff4444", valSize: 13));
                p.Children.Add(AccBox("Saldo atual", $"R$ {_saldo:N2}", margin: new Thickness(0,8,0,0)));
            });
            ActVoltar();
        }

        void TelaExtrato()
        {
            _estado = "res";
            var rsp = _cobol.Enviar(new AtmRequest { Operacao = 4, Cartao = _cartao });
            SetScreen("EXTRATO", p =>
            {
                p.Children.Add(AccBox("Titular", _nome, margin: new Thickness(0,0,0,14)));
                p.Children.Add(Txt("Ultimas transacoes:", "#bbb", 13, margin: new Thickness(0,0,0,8)));
                if (string.IsNullOrWhiteSpace(rsp.Ext1))
                    p.Children.Add(Txt("Nenhuma transacao encontrada.", "#555", 12, center: true));
                else
                    foreach (var linha in new[] { rsp.Ext1, rsp.Ext2, rsp.Ext3 })
                        if (!string.IsNullOrWhiteSpace(linha))
                            p.Children.Add(ExtratoLinha(linha));
                p.Children.Add(Txt("Imprimindo comprovante ->", "#EC7000", 11, FontWeights.Bold, center: true, margin: new Thickness(0,14,0,0)));
            });
            ActVoltar();
            ImprimirRecibo(rsp);
        }

        void TelaErroSenha()
        {
            _estado = "res";
            SetScreen("SENHA INCORRETA", p =>
            {
                p.Children.Add(Txt("Senha incorreta", "#ff4444", 15, FontWeights.Bold, margin: new Thickness(0,0,0,16)));
                p.Children.Add(Txt("Verifique e tente novamente.", "#bbb", 13, center: true));
                p.Children.Add(Txt("Apos 3 tentativas o cartao e bloqueado.", "#ffaa00", 11, center: true, margin: new Thickness(0,14,0,0)));
            });
            ActVoltar();
        }

        void TelaBloqueado()
        {
            _estado = "res";
            SetScreen("CARTAO BLOQUEADO", p =>
            {
                p.Children.Add(Txt("Cartao Bloqueado", "#ff4444", 15, FontWeights.Bold, margin: new Thickness(0,0,0,16)));
                p.Children.Add(Txt("Excesso de tentativas de senha.", "#bbb", 13, center: true));
                p.Children.Add(AccBox("Central de Atendimento", "0800-721-1234", valSize: 22, margin: new Thickness(0,16,0,0)));
            });
            ActVoltar();
        }

        void TelaConfSair()
        {
            _estado = "sair";
            SetScreen("ENCERRAR SESSAO", p =>
            {
                p.Children.Add(Txt("Deseja encerrar a sessao?", "#bbb", 14, center: true, margin: new Thickness(0,0,0,18)));
                p.Children.Add(Txt("Retire seu cartao apos confirmar.", "#555", 11, center: true));
            });
            ActSimNao(TelaObrigado, TelaMenu);
        }

        void TelaObrigado()
        {
            _estado = "fim"; _nome = ""; _cartao = "";
            SetScreen("ATE LOGO!", p =>
            {
                p.HorizontalAlignment = HorizontalAlignment.Center;
                p.Children.Add(Txt("Obrigado por usar o Fuseti Banco!", "#EC7000", 15, FontWeights.ExtraBold, center: true, margin: new Thickness(0,40,0,10)));
                p.Children.Add(Txt("Retire seu cartao", "#bbb", 13, center: true, margin: new Thickness(0,0,0,20)));
                p.Children.Add(Txt("fusetibanco.com.br", "#444", 11, center: true));
            });
            ActProc();
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (_, _) => { t.Stop(); TelaCartao(); };
            t.Start();
        }

        // ── PAPEL DO EXTRATO ──
        void ImprimirRecibo(AtmResponse rsp)
        {
            ReciboContent.Children.Clear();
            var fp = new FontFamily("Courier New");

            void RLinha(string txt, bool bold = false) =>
                ReciboContent.Children.Add(new TextBlock
                {
                    Text = txt, FontFamily = fp, FontSize = 11,
                    FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = Brushes.DimGray, Margin = new Thickness(0,1,0,0)
                });
            void RRow(string l, string r) =>
                ReciboContent.Children.Add(new Grid
                {
                    Children =
                    {
                        new TextBlock { Text=l, FontFamily=fp, FontSize=10, Foreground=Brushes.Gray },
                        new TextBlock { Text=r, FontFamily=fp, FontSize=10,
                            HorizontalAlignment=HorizontalAlignment.Right, Foreground=Brushes.DimGray }
                    }
                });
            void RSep() => ReciboContent.Children.Add(new Rect
            {
                Height=1, Fill=new SolidColorBrush(Color.FromRgb(180,180,165)), Margin=new Thickness(0,5,0,0)
            });

            RLinha("** FUSETI BANCO **", true);
            RLinha("Extrato de Conta Corrente");
            RSep();
            RRow("Data :", DateTime.Now.ToString("dd/MM/yyyy"));
            RRow("Hora :", DateTime.Now.ToString("HH:mm"));
            RRow("Cartao:", "****" + (_cartao.Length >= 4 ? _cartao[^4..] : _cartao));
            RRow("Titular:", _nome.Split(' ')[0]);
            RSep();
            RLinha("LANCAMENTOS", true);
            RSep();
            foreach (var linha in new[] { rsp.Ext1, rsp.Ext2, rsp.Ext3 })
                if (!string.IsNullOrWhiteSpace(linha))
                    ReciboContent.Children.Add(new TextBlock
                    {
                        Text=linha, FontFamily=fp, FontSize=10,
                        Foreground=Brushes.Gray, Margin=new Thickness(0,2,0,0)
                    });
            RSep();
            RRow("SALDO ATUAL:", $"R$ {_saldo:N2}");
            RSep();
            RLinha("Obrigado, Fuseti Banco!");

            Dispatcher.BeginInvoke(() =>
            {
                var da = new DoubleAnimation(0, 320, new Duration(TimeSpan.FromSeconds(2.2)))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                ReciboBorder.BeginAnimation(HeightProperty, da);
            }, DispatcherPriority.Background);
        }

        void EsconderRecibo()
        {
            ReciboBorder.BeginAnimation(HeightProperty, null);
            ReciboBorder.Height = 0;
            CedulasCanvas.Children.Clear();
        }

        // ── CEDULAS ──
        void DispensarCedulas(decimal valor)
        {
            CedulasCanvas.Children.Clear();
            var notas = CalcNotas((int)valor);
            double[] rx = { -4, 3, -2, 4, -1, 2 };
            double[] xx = { -5, 8, -3, 12, -6, 10 };

            for (int i = 0; i < notas.Count && i < 6; i++)
            {
                var nota = CriarNota(notas[i]);
                var tt = new TranslateTransform { Y = -90 };
                nota.RenderTransform = new TransformGroup
                    { Children = { new RotateTransform(rx[i % 6]) { CenterX=85, CenterY=40 }, tt } };
                Canvas.SetLeft(nota, 20 + xx[i % 6]);
                Canvas.SetTop(nota, 10);
                CedulasCanvas.Children.Add(nota);

                var anim = new DoubleAnimation(-90, i * 3,
                    new Duration(TimeSpan.FromSeconds(0.7)))
                {
                    BeginTime = TimeSpan.FromSeconds(i * 0.18),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                tt.BeginAnimation(TranslateTransform.YProperty, anim);
            }
        }

        static System.Collections.Generic.List<int> CalcNotas(int valor)
        {
            var lista = new System.Collections.Generic.List<int>();
            foreach (var d in new[] { 100, 50, 20 })
                while (valor >= d && lista.Count < 7) { lista.Add(d); valor -= d; }
            return lista;
        }

        Border CriarNota(int denom)
        {
            var (bg1, bg2, stripeColor) = denom switch
            {
                100 => ("#1a3a6c", "#0e2248", "#2196F3"),
                50  => ("#1a5c2a", "#0e3d1a", "#4caf50"),
                _   => ("#5c3a1a", "#3a2210", "#ff9800")
            };
            var nota = new Border
            {
                Width=170, Height=80, CornerRadius=new CornerRadius(6),
                BorderThickness=new Thickness(1),
                BorderBrush=new SolidColorBrush(Color.FromRgb(60,80,60)),
                Background=new LinearGradientBrush(
                    (Color)ColorConverter.ConvertFromString(bg1)!,
                    (Color)ColorConverter.ConvertFromString(bg2)!, 45)
            };
            nota.Effect = new System.Windows.Media.Effects.DropShadowEffect
                { Color=Colors.Black, BlurRadius=12, ShadowDepth=4, Opacity=.7 };

            var grid = new Grid();
            grid.Children.Add(new TextBlock
            {
                Text=$"{denom}", FontSize=28, FontWeight=FontWeights.Black,
                FontFamily=new FontFamily("Georgia"),
                Foreground=new SolidColorBrush(Color.FromArgb(220,200,240,210)),
                Margin=new Thickness(9,7,0,0), VerticalAlignment=VerticalAlignment.Top
            });
            grid.Children.Add(new TextBlock
            {
                Text="REAIS", FontSize=10, FontWeight=FontWeights.Bold,
                Foreground=new SolidColorBrush(Color.FromArgb(150,200,240,210)),
                Margin=new Thickness(10,0,0,10), VerticalAlignment=VerticalAlignment.Bottom
            });
            grid.Children.Add(new TextBlock
            {
                Text="FUSETI BANCO", FontSize=7.5, FontWeight=FontWeights.Bold,
                Foreground=new SolidColorBrush(Color.FromArgb(140,200,240,210)),
                HorizontalAlignment=HorizontalAlignment.Right,
                VerticalAlignment=VerticalAlignment.Bottom,
                Margin=new Thickness(0,0,18,8)
            });
            grid.Children.Add(new Border
            {
                Width=12, HorizontalAlignment=HorizontalAlignment.Right,
                Background=new LinearGradientBrush(
                    (Color)ColorConverter.ConvertFromString(stripeColor)!,
                    Colors.Transparent, 90),
                Opacity=0.35, CornerRadius=new CornerRadius(0,6,6,0)
            });
            nota.Child = grid;
            return nota;
        }

        // ── UI helpers ──
        static TextBlock Txt(string text, string color, double size,
            FontWeight? weight=null, bool center=false, Thickness? margin=null) =>
            new()
            {
                Text=text,
                Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)!),
                FontSize=size, FontWeight=weight ?? FontWeights.Normal,
                TextWrapping=TextWrapping.Wrap,
                HorizontalAlignment=center ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                Margin=margin ?? new Thickness(0)
            };

        static Border CardBox(string name, string text, double fontSize=16)
        {
            var tb = new TextBlock
            {
                Name=name, Text=text,
                FontFamily=new FontFamily("Courier New"),
                FontSize=fontSize,
                Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC7000")!),
                HorizontalAlignment=HorizontalAlignment.Center
            };
            return new Border
            {
                Background=new SolidColorBrush(Color.FromRgb(12,12,12)),
                BorderBrush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC7000")!),
                BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(8),
                Padding=new Thickness(12,10,0,0), Margin=new Thickness(0,8,0,0),
                Child=tb
            };
        }

        static Border AccBox(string label, string value,
            string valColor="#ffffff", double valSize=15, Thickness? margin=null)
        {
            var p = new StackPanel();
            p.Children.Add(new TextBlock
                { Text=label.ToUpper(), FontSize=10,
                  Foreground=new SolidColorBrush(Color.FromRgb(80,80,80)) });
            p.Children.Add(new TextBlock
                { Text=value, FontSize=valSize, FontWeight=FontWeights.SemiBold,
                  Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(valColor)!),
                  Margin=new Thickness(0,2,0,0) });
            return new Border
            {
                Background=new SolidColorBrush(Color.FromRgb(12,12,12)),
                CornerRadius=new CornerRadius(8), Padding=new Thickness(12,10,0,0),
                Margin=margin ?? new Thickness(0), Child=p
            };
        }

        Button MenuOpt(string num, string title, string sub, Action click)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });

            var badge = new Border
            {
                Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC7000")!),
                Width=30, Height=30, CornerRadius=new CornerRadius(8),
                Child=new TextBlock { Text=num, Foreground=Brushes.White,
                    HorizontalAlignment=HorizontalAlignment.Center,
                    VerticalAlignment=VerticalAlignment.Center,
                    FontWeight=FontWeights.ExtraBold, FontSize=13 }
            };
            Grid.SetColumn(badge, 0);

            var info = new StackPanel { Margin=new Thickness(12,0,0,0) };
            info.Children.Add(new TextBlock { Text=title, Foreground=Brushes.White,
                FontSize=14, FontWeight=FontWeights.SemiBold });
            info.Children.Add(new TextBlock { Text=sub,
                Foreground=new SolidColorBrush(Color.FromRgb(80,80,80)), FontSize=11 });
            Grid.SetColumn(info, 1);

            var arr = new TextBlock { Text=">",
                Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC7000")!),
                FontSize=20, VerticalAlignment=VerticalAlignment.Center };
            Grid.SetColumn(arr, 2);

            grid.Children.Add(badge);
            grid.Children.Add(info);
            grid.Children.Add(arr);

            var btn = new Button
            {
                Content=grid, Style=(Style)FindResource("MenuOptStyle"),
                Margin=new Thickness(0,0,0,8)
            };
            btn.Click += (_, _) => click();
            return btn;
        }

        static Border ExtratoLinha(string linha) =>
            new()
            {
                BorderBrush=new SolidColorBrush(Color.FromRgb(22,22,22)),
                BorderThickness=new Thickness(0,0,0,1), Padding=new Thickness(0,6,0,0),
                Child=new TextBlock { Text=linha, FontSize=12,
                    Foreground=new SolidColorBrush(Color.FromRgb(150,150,150)) }
            };

        FrameworkElement Spinner()
        {
            var e = new Ellip
            {
                Width=42, Height=42, HorizontalAlignment=HorizontalAlignment.Center,
                Stroke=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EC7000")!),
                StrokeThickness=3.5, StrokeDashArray=new DoubleCollection { 2.8, 1 }
            };
            var rot = new RotateTransform { CenterX=21, CenterY=21 };
            e.RenderTransform = rot;
            rot.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(0.8)))
                { RepeatBehavior=RepeatBehavior.Forever });
            return e;
        }
    }
}
