using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace Proyecto_final
{
    public partial class FrmEmpresas : Form
    {
        private int idSeleccionado = 0;

        public FrmEmpresas()
        {
            InitializeComponent();
        
        btnGuardar.Click += btnGuardar_Click;
            btnModificar.Click += btnModificar_Click;
            btnEliminar.Click += btnEliminar_Click;
            btnLimpiar.Click += btnLimpiar_Click;
            dgvEmpresas.CellClick += dgvEmpresas_CellClick;
            txtBuscar.TextChanged += txtBuscar_TextChanged;
        }

        private void FrmEmpresas_Load(object sender, EventArgs e)
        {
            CargarCiudades();
            CargarEmpresas("");
        }

        private void CargarCiudades()
        {
            string sql = "SELECT id_ciudad, nombre + ' (' + provincia + ')' AS ciudad FROM ciudades ORDER BY nombre";

            cboCiudad.DisplayMember = "ciudad";     
            cboCiudad.ValueMember = "id_ciudad";     
            cboCiudad.DataSource = ObtenerTabla(sql);
            cboCiudad.SelectedIndex = -1;
        }

        private DataTable ObtenerTabla(string sql)
        {
            DataTable dt = new DataTable();
            using (SqlConnection cn = Conexion.Obtener())
            using (SqlDataAdapter da = new SqlDataAdapter(sql, cn))
            {
                da.Fill(dt);
            }
            return dt;
        }

        private void CargarEmpresas(string filtro)
        {
            string sql = @"
                SELECT e.id_empresa, e.nombre AS Empresa, e.ruc AS RUC, e.telefono AS Telefono,
                       e.correo AS Correo, e.direccion AS Direccion, c.nombre AS Ciudad,
                       e.id_ciudad
                FROM empresas e
                INNER JOIN ciudades c ON e.id_ciudad = c.id_ciudad
                WHERE e.nombre LIKE @filtro OR e.ruc LIKE @filtro OR c.nombre LIKE @filtro
                ORDER BY e.nombre";

            DataTable dt = new DataTable();
            using (SqlConnection cn = Conexion.Obtener())
            using (SqlCommand cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@filtro", "%" + filtro + "%");
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }

            dgvEmpresas.DataSource = dt;

            dgvEmpresas.Columns["id_empresa"].Visible = false;
            dgvEmpresas.Columns["id_ciudad"].Visible = false;
        }

      
        private bool Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                Aviso("Escribe el nombre de la empresa.");
                txtNombre.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtRuc.Text))
            {
                Aviso("Escribe el RUC de la empresa.");
                txtRuc.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtCorreo.Text) || !txtCorreo.Text.Contains("@"))
            {
                Aviso("Escribe un correo válido (debe tener @).");
                txtCorreo.Focus();
                return false;
            }
            if (cboCiudad.SelectedIndex == -1)
            {
                Aviso("Selecciona una ciudad.");
                return false;
            }
            return true;
        }

        private void Aviso(string mensaje)
        {
            MessageBox.Show(mensaje, "Falta información", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private object TextoONulo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return DBNull.Value;
            return texto.Trim();
        }

        private void AgregarParametros(SqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@nombre", txtNombre.Text.Trim());
            cmd.Parameters.AddWithValue("@ruc", txtRuc.Text.Trim());
            cmd.Parameters.AddWithValue("@telefono", TextoONulo(txtTelefono.Text));
            cmd.Parameters.AddWithValue("@correo", txtCorreo.Text.Trim());
            cmd.Parameters.AddWithValue("@direccion", TextoONulo(txtDireccion.Text));
            cmd.Parameters.AddWithValue("@id_ciudad", cboCiudad.SelectedValue);
        }

        private bool Ejecutar(SqlCommand cmd)
        {
            try
            {
                cmd.Connection.Open();
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                
                Aviso("Ya existe una empresa con ese RUC o ese correo.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                
                Aviso("No se puede eliminar: esta empresa tiene ofertas registradas.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            return false;
        }

        
        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!Validar()) return;

            string sql = @"INSERT INTO empresas (nombre, ruc, telefono, correo, direccion, id_ciudad)
                           VALUES (@nombre, @ruc, @telefono, @correo, @direccion, @id_ciudad)";

            using (SqlConnection cn = Conexion.Obtener())
            using (SqlCommand cmd = new SqlCommand(sql, cn))
            {
                AgregarParametros(cmd);
                if (Ejecutar(cmd))
                {
                    MessageBox.Show("Empresa guardada.", "Listo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Limpiar();
                    CargarEmpresas("");
                }
            }
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (idSeleccionado == 0)
            {
                Aviso("Primero selecciona una empresa de la tabla.");
                return;
            }
            if (!Validar()) return;

            string sql = @"UPDATE empresas SET nombre = @nombre, ruc = @ruc, telefono = @telefono,
                           correo = @correo, direccion = @direccion, id_ciudad = @id_ciudad
                           WHERE id_empresa = @id";

            using (SqlConnection cn = Conexion.Obtener())
            using (SqlCommand cmd = new SqlCommand(sql, cn))
            {
                AgregarParametros(cmd);
                cmd.Parameters.AddWithValue("@id", idSeleccionado);
                if (Ejecutar(cmd))
                {
                    MessageBox.Show("Empresa modificada.", "Listo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Limpiar();
                    CargarEmpresas("");
                }
            }
        }

        
        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (idSeleccionado == 0)
            {
                Aviso("Primero selecciona una empresa de la tabla.");
                return;
            }

            DialogResult r = MessageBox.Show("¿Seguro que quieres eliminar esta empresa?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;

            using (SqlConnection cn = Conexion.Obtener())
            using (SqlCommand cmd = new SqlCommand("DELETE FROM empresas WHERE id_empresa = @id", cn))
            {
                cmd.Parameters.AddWithValue("@id", idSeleccionado);
                if (Ejecutar(cmd))
                {
                    MessageBox.Show("Empresa eliminada.");
                    Limpiar();
                    CargarEmpresas("");
                }
            }
        }

        
        private void dgvEmpresas_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;   

            DataGridViewRow fila = dgvEmpresas.Rows[e.RowIndex];
            idSeleccionado = Convert.ToInt32(fila.Cells["id_empresa"].Value);
            txtNombre.Text = fila.Cells["Empresa"].Value.ToString();
            txtRuc.Text = fila.Cells["RUC"].Value.ToString();
            txtTelefono.Text = fila.Cells["Telefono"].Value.ToString();
            txtCorreo.Text = fila.Cells["Correo"].Value.ToString();
            txtDireccion.Text = fila.Cells["Direccion"].Value.ToString();
            cboCiudad.SelectedValue = fila.Cells["id_ciudad"].Value;
        }

       
        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            CargarEmpresas(txtBuscar.Text.Trim());
        }

       
        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void Limpiar()
        {
            idSeleccionado = 0;
            txtNombre.Clear();
            txtRuc.Clear();
            txtTelefono.Clear();
            txtCorreo.Clear();
            txtDireccion.Clear();
            cboCiudad.SelectedIndex = -1;
            txtNombre.Focus();
        }
    }
}