using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;

namespace archivo_de_acceso_directo
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

        }
        string archivoDatos;
        const int tamañoRegistro = 50; // bytes per record (fixed)

        // Use ASCII so each character is exactly one byte (fixed-size records).
        // If you need accented chars, switch to a different fixed-width scheme
        // and update tamañoRegistro accordingly.

        private string FormatearRegistro(int clave, string nombre)
        {
            string claveStr = clave.ToString().PadRight(10).Substring(0, 10);
            string nombreStr = (nombre ?? string.Empty).PadRight(40).Substring(0, 40);
            return claveStr + nombreStr; // total 50 chars
        }
        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(archivoDatos))
            {
                MessageBox.Show("Seleccione un archivo primero.");
                return;
            }

            if (!int.TryParse(txtClave.Text, out int clave) || clave < 0)
            {
                MessageBox.Show("Clave inválida");
                return;
            }

            string nombre = txtNombre.Text ?? string.Empty;

            // Prepare fixed-size byte buffer (tamañoRegistro bytes)
            string registro = FormatearRegistro(clave, nombre);
            byte[] recordBytes = Encoding.ASCII.GetBytes(registro);

            if (recordBytes.Length != tamañoRegistro)
            {
                // Should not happen, but guard anyway
                Array.Resize(ref recordBytes, tamañoRegistro);
            }

            using (FileStream fs = new FileStream(archivoDatos, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
            {
                long posicion = (long)clave * tamañoRegistro;
                fs.Seek(posicion, SeekOrigin.Begin);
                fs.Write(recordBytes, 0, recordBytes.Length);
            }

            MessageBox.Show("Registro guardado correctamente");
            CargarDatos();
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(archivoDatos) || !File.Exists(archivoDatos))
            {
                MessageBox.Show("Seleccione un archivo primero.");
                return;
            }

            if (!int.TryParse(txtClave.Text, out int clave) || clave < 0)
            {
                MessageBox.Show("Clave inválida");
                return;
            }

            using (FileStream fs = new FileStream(archivoDatos, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                long posicion = (long)clave * tamañoRegistro;

                if (posicion >= fs.Length)
                {
                    MessageBox.Show("No encontrado");
                    return;
                }

                fs.Seek(posicion, SeekOrigin.Begin);

                byte[] buffer = new byte[tamañoRegistro];
                int read = fs.Read(buffer, 0, buffer.Length);

                if (read < tamañoRegistro)
                {
                    MessageBox.Show("Registro incompleto o corrupto");
                    return;
                }

                string registro = Encoding.ASCII.GetString(buffer).Trim('\0').Trim();
                if (string.IsNullOrWhiteSpace(registro))
                {
                    MessageBox.Show("No encontrado");
                    return;
                }

                txtNombre.Text = registro.Substring(10).Trim();
            }
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            btnGuardar_Click(sender, e);
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(archivoDatos) || !File.Exists(archivoDatos))
            {
                MessageBox.Show("Seleccione un archivo primero.");
                return;
            }

            if (!int.TryParse(txtClave.Text, out int clave) || clave < 0)
            {
                MessageBox.Show("Clave inválida");
                return;
            }

            using (FileStream fs = new FileStream(archivoDatos, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                long posicion = (long)clave * tamañoRegistro;
                if (posicion >= fs.Length)
                {
                    MessageBox.Show("No encontrado");
                    return;
                }

                fs.Seek(posicion, SeekOrigin.Begin);

                byte[] buffer = new byte[tamañoRegistro]; // zeros = deleted
                fs.Write(buffer, 0, buffer.Length);
            }

            CargarDatos();
        }
        private void CargarDatos()
        {
            if (!File.Exists(archivoDatos))
                return;
            List<dynamic> lista = new List<dynamic>();

            using (FileStream fs = new FileStream(archivoDatos, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                long count = fs.Length / tamañoRegistro;
                byte[] buffer = new byte[tamañoRegistro];

                for (int i = 0; i < count; i++)
                {
                    fs.Seek((long)i * tamañoRegistro, SeekOrigin.Begin);
                    int read = fs.Read(buffer, 0, buffer.Length);
                    if (read < tamañoRegistro)
                        break;

                    string registro = Encoding.ASCII.GetString(buffer).Trim('\0').Trim();

                    if (!string.IsNullOrWhiteSpace(registro))
                    {
                        if (int.TryParse(registro.Substring(0, 10).Trim(), out int clave))
                        {
                            string nombre = registro.Substring(10).Trim();
                            lista.Add(new { Clave = clave, Nombre = nombre });
                        }
                    }
                }
            }

            dataGridView1.DataSource = lista;
        }

        private void btnSeleccionarArchivo_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Archivos DAT (*.dat)|*.dat|Todos los archivos (*.*)|*.*";
            ofd.Title = "Seleccionar archivo de acceso directo";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                archivoDatos = ofd.FileName;
                // Ensure file exists
                if (!File.Exists(archivoDatos))
                    using (File.Create(archivoDatos)) { }

                MessageBox.Show("Archivo seleccionado correctamente");
                CargarDatos();
            }
        }

        private void btnGuardarComo_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Archivo DAT (*.dat)|*.dat";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                if (string.IsNullOrEmpty(archivoDatos) || !File.Exists(archivoDatos))
                {
                    // Create an empty file at the destination and use it as the data file
                    using (File.Create(sfd.FileName)) { }
                    archivoDatos = sfd.FileName;
                }
                else
                {
                    File.Copy(archivoDatos, sfd.FileName, true);
                }

                MessageBox.Show("Archivo guardado correctamente");
            }
        }
    }
}
