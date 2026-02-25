using MaterialSkin;
using MaterialSkin.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.Configuration; // نیاز به نصب پکیج

namespace LeitnerPopUp
{
    public partial class MainForm : MaterialForm
    {
        private readonly IConfiguration _configuration;
        // سایر سرویس‌ها را اینجا اضافه کن

        // DI Constructor
        public MainForm(IConfiguration configuration /*, سایر سرویس‌ها */)
        {
            _configuration = configuration;
            InitializeComponent();
            var skinManager = MaterialSkinManager.Instance;
            skinManager.AddFormToManage(this);
        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}
