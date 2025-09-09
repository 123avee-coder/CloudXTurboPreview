using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CloudXTurboPreview
{
    public partial class PreviewLogin : Form
    {
        public PreviewLogin()
        {
            InitializeComponent();
        }

        private void PreviewLogin_Load(object sender, EventArgs e)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            CheckForIllegalCrossThreadCalls = false;
            txtUserID.Focus();
        }

        private void label3_MouseMove(object sender, MouseEventArgs e)
        {
            txtPassword.PasswordChar = '\0';
        }

        private void button1_Click(object sender, EventArgs e)
        {

        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (txtUserID.Text.Trim() == string.Empty)
            {
                txtUserID.Focus();
                return;
            }
            else if (txtPassword.Text.Trim() == string.Empty)
            {
                txtPassword.Focus();
                return;
            }
            string Password = txtPassword.Text.Trim();
            string UserId = txtUserID.Text.Trim();
            try
            {
                var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(txtPassword.Text.Trim());
                Password = Convert.ToBase64String(plainTextBytes);
                

                string CheckUserQuery = $"select username from users where username='{UserId}' and isactive='1' ";
               
                DataTable dt = General.GEtDbData(CheckUserQuery);
                if (dt == null)
                {
                   // CustomMessageBox.Show("User Id Not Exist !", CustomeBoxIcon.Information, CustomeBoxButton.OK);
                    return;
                }
                CheckUserQuery = $"select username,password,uid from users where username='{UserId}' and password='{Password}' limit 1 ";
                dt = General.GEtDbData(CheckUserQuery);
                if (dt != null)
                {
                    if (Convert.ToString(dt.Rows[0]["username"]) == UserId && Convert.ToString(dt.Rows[0]["password"]) == Password)
                    {
                       General.Log("[MainWindow](Btn_Login_Click) Voging With User =>" + UserId);
                        PreviewParent _objmain = new PreviewParent();
                        General.PreviewUser = UserId;
                        _objmain.Show();
                        this.Hide();
                    }
                    else
                    {
                        //CustomMessageBox.Show("Invalid User Id and Password !", CustomeBoxIcon.Information, CustomeBoxButton.OK);
                        return;
                    }
                }
                else
                {
                    //CustomMessageBox.Show("Invalid User Id and Password !", CustomeBoxIcon.Information, CustomeBoxButton.OK);
                    return;
                }
            }
            catch (Exception ex)
            {
                General.Log("[MainWindow](Btn_Login_Click) Error In Sending Queue Command =>" + ex.ToString());
            }
        }

        private void label3_MouseLeave(object sender, EventArgs e)
        {
            txtPassword.PasswordChar = '*';
        }

        private void txtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                btnLogin.PerformClick();   // Simulate button click
                e.Handled = true;
                e.SuppressKeyPress = true;  // Prevent ding sound
            }
        }
    }
}
