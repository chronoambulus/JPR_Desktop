using System;
using System.Runtime.InteropServices;

namespace JPR_Desktop
{
    public sealed class FiltroBotoesGigantes : IDisposable
    {
        private const int TIPO_HOOK_TECLADO = 13;
        private const int MSG_TECLA_BAIXO = 0x0100;
        private const int MSG_TECLA_CIMA = 0x0101;
        private const int MSG_SYS_TECLA_BAIXO = 0x0104;
        private const int MSG_SYS_TECLA_CIMA = 0x0105;
        private const uint TECLA_ENTER = 0x0D;
        private const uint BIT_TECLA_ESTENDIDA = 0x01; // Corresponde à flag E0 dos botões gigantes

        [StructLayout(LayoutKind.Sequential)]
        private struct DadosTeclaGlobal
        {
            public uint CodigoVirtual;
            public uint ScanCode;
            public uint Sinalizadores;
            public uint Momento;
            public IntPtr InformacaoExtra;
        }

        private delegate IntPtr DelegadoTeclado(int codigo, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, DelegadoTeclado callback, IntPtr modulo, uint idThread);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr identificadorHook);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr identificadorHook, int codigo, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? nomeModulo);

        private readonly Func<bool> podeReceberBotoeira;
        private readonly DelegadoTeclado callbackMantidoEmMemoria;
        private IntPtr identificadorHook = IntPtr.Zero;

        public FiltroBotoesGigantes(Func<bool> verificarSeJprAguardaBotoeira)
        {
            podeReceberBotoeira = verificarSeJprAguardaBotoeira;
            callbackMantidoEmMemoria = ProcessarTecla;
            identificadorHook = SetWindowsHookEx(
                TIPO_HOOK_TECLADO,
                callbackMantidoEmMemoria,
                GetModuleHandle(null),
                0);
        }

        private IntPtr ProcessarTecla(int codigo, IntPtr wParam, IntPtr lParam)
        {
            if (codigo >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == MSG_TECLA_BAIXO || msg == MSG_TECLA_CIMA ||
                    msg == MSG_SYS_TECLA_BAIXO || msg == MSG_SYS_TECLA_CIMA)
                {
                    var dados = Marshal.PtrToStructure<DadosTeclaGlobal>(lParam);

                    // Só intercepta o Enter estendido (E0), deixando o Enter normal livre
                    if (dados.CodigoVirtual == TECLA_ENTER && (dados.Sinalizadores & BIT_TECLA_ESTENDIDA) != 0)
                    {
                        bool liberarParaJpr = false;
                        try
                        {
                            liberarParaJpr = podeReceberBotoeira();
                        }
                        catch { }

                        if (!liberarParaJpr)
                        {
                            return (IntPtr)1; // Descarta o toque antes de chegar a qualquer janela
                        }
                    }
                }
            }

            return CallNextHookEx(identificadorHook, codigo, wParam, lParam);
        }

        public void Dispose()
        {
            if (identificadorHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(identificadorHook);
                identificadorHook = IntPtr.Zero;
            }
        }
    }
}