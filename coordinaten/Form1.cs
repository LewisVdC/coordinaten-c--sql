using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Configuration;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace coordinaten
{
    public partial class Form1 : Form
    {
        bool drawing = false;
        List<int> ids = new List<int>();
        List<int> xlist = new List<int>();
        List<int> ylist = new List<int>();
        List<int> zlist = new List<int>();
        List<Point> points = new List<Point>();
        int trackBar1old = 0;
        int trackBar2old = 0;
        int newpoints = 0;
        int point1id = 0;
        int point2id = 0;
        Dictionary<int, List<int>> connections = new Dictionary<int, List<int>>(); // huuh
        Pen pen = new Pen(Brushes.Red, 10);

        public Form1()
        {
            InitializeComponent();
            trackBar1.Minimum = 0;
            trackBar1.Maximum = 1000;
            trackBar1.SmallChange = 1;
            trackBar1.LargeChange = 10;
            trackBar1.TickFrequency = 0;
            trackBar1.Value = (trackBar1.Maximum + trackBar1.Minimum) / 2;
            trackBar2.Minimum = 0;
            trackBar2.Maximum = 1000;
            trackBar2.SmallChange = 1;
            trackBar2.LargeChange = 10;
            trackBar2.TickFrequency = 0;
            trackBar2.Value = (trackBar2.Maximum + trackBar2.Minimum) / 2;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string connectionstring =
                @"Data Source=127.0.0.1; Initial Catalog=coordinates; User ID=root; Password=root";

            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                int x = Convert.ToInt32(textBox1.Text);
                int y = Convert.ToInt32(textBox2.Text);
                int z = Convert.ToInt32(textBox3.Text);

                MySqlCommand command = connection.CreateCommand();

                command.CommandText = "insert into coordinatestable (x, y, z) values (@x, @y, @z);";

                command.Parameters.AddWithValue("@x", x);
                command.Parameters.AddWithValue("@y", y);
                command.Parameters.AddWithValue("@z", z);

                command.ExecuteNonQuery();

                newpoints = 2;
            }
        }

        private void update()
        {
            pictureBox1.Invalidate();
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            // 99% of this shouldnt be in the invalidate function what am i doing
            ids.Clear();
            xlist.Clear();
            ylist.Clear();
            zlist.Clear();
            points.Clear();

            string connectionstring =
                @"Data Source=127.0.0.1;Initial Catalog=coordinates;User ID=root;Password=root";

            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                using (
                    MySqlCommand command = new MySqlCommand(
                        "select id, x, y, z from coordinatestable;",
                        connection
                    )
                )
                {
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ids.Add(reader.GetInt32(0));
                            xlist.Add(reader.GetInt32(1));
                            ylist.Add(reader.GetInt32(2));
                            zlist.Add(reader.GetInt32(3));
                        }
                    }
                }
            }

            if (
                trackBar1.Value != trackBar1old
                || trackBar2.Value != trackBar2old
                || newpoints == 2
            )
            {
                newpoints = 1;
            }
            else
            {
                newpoints = 0;
            }

            connections.Clear();

            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand command = new MySqlCommand(
                    "select point_id, connected_to from point_connections;",
                    connection
                );

                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int a = reader.GetInt32(0);
                        int b = reader.GetInt32(1);

                        if (!connections.ContainsKey(a))
                            connections[a] = new List<int>();

                        connections[a].Add(b);
                    }
                }
            }

            trackBar1old = trackBar1.Value;
            trackBar2old = trackBar2.Value;

            e.Graphics.Clear(Color.White);

            /*
            for (int i = 0; i <= 255; i++)
            {
                for (int ii = 0; ii <= 255; ii++)
                {
                    using (Pen colorpen = new Pen(Color.FromArgb(i, ii, 0)))
                    {
                        e.Graphics.DrawRectangle(colorpen, i, ii, 1, 1);
                    }
                }
            }
            */
            if (ids.Count != 0)
            {
                /*
                Console.WriteLine(ids[0]);
                Console.WriteLine(xlist[0]);
                Console.WriteLine(ylist[0]);
                Console.WriteLine(zlist[0]);
                */

                foreach (int id in ids)
                {
                    //e.Graphics.FillEllipse(Brushes.Red, xlist[id - 1], ylist[id - 1], 10, 10);

                    // 3d
                    double radY = (trackBar1.Value + 500) * 60.0 / 500.0 * Math.PI / 180.0;
                    double radX = (-trackBar2.Value + 500) * 60.0 / 500.0 * Math.PI / 180.0;

                    double cx = 600;
                    double cy = 600;
                    double cz = 75;

                    double x = xlist[id - 1] - cx;
                    double y = ylist[id - 1] - cy;
                    double z = zlist[id - 1] - cz;

                    double xz = x * Math.Cos(radY) - z * Math.Sin(radY);
                    double zz = x * Math.Sin(radY) + z * Math.Cos(radY);

                    double yz = y * Math.Cos(radX) - zz * Math.Sin(radX);
                    double zz2 = y * Math.Sin(radX) + zz * Math.Cos(radX);

                    double distance = 5000; // reality breaks when too close?? maybe cap point height
                    double factor = distance / (distance + zz2);

                    float screenX = (float)(xz * factor + cx);
                    float screenY = (float)(yz * factor + cy);

                    points.Add(new Point((int)screenX, (int)screenY));
                }

                foreach (int id in ids)
                {
                    if (connections.TryGetValue(id - 1, out var connectedList))
                    {
                        foreach (int connected in connectedList)
                        {
                            e.Graphics.DrawLine(
                                pen,
                                points[id - 1].X + 5,
                                points[id - 1].Y + 5,
                                points[connected - 0].X + 5,
                                points[connected - 0].Y + 5
                            );
                        }
                    }
                }

                if (newpoints == 1)
                {
                    listBox1.Items.Clear();
                    connectbutton.Enabled = false;
                    listBox2.Items.Clear();
                }

                foreach (Point point in points)
                {
                    e.Graphics.FillEllipse(Brushes.Red, point.X, point.Y, 10, 10);

                    if (newpoints == 1)
                    {
                        listBox1.Items.Add(point);
                    }
                    if (listBox1.SelectedItem != null)
                    {
                        if (listBox1.SelectedItem.ToString().Equals(point.ToString()))
                        {
                            e.Graphics.FillEllipse(Brushes.Green, point.X, point.Y, 10, 10);
                            point1id = points.IndexOf(point);
                        }
                    }
                    if (listBox2.SelectedItem != null)
                    {
                        if (listBox2.SelectedItem.ToString().Equals(point.ToString()))
                        {
                            e.Graphics.FillEllipse(Brushes.Blue, point.X, point.Y, 10, 10);
                            point2id = points.IndexOf(point);
                        }
                    }
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            drawing = !drawing;

            if (drawing == true)
            {
                timer1.Start();
            }
            else
            {
                timer1.Stop();
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            clear();
        }

        void clear()
        {
            string connectionstring =
                @"Data Source=127.0.0.1; Initial Catalog=coordinates; User ID=root; Password=root";

            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand command = connection.CreateCommand();

                command.CommandText = "TRUNCATE TABLE coordinatestable;";

                command.ExecuteNonQuery();

                command.CommandText = "TRUNCATE TABLE point_connections;";

                command.ExecuteNonQuery();
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            pictureBox1.Invalidate();
        }

        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            listBox2.Items.Clear();
            connectbutton.Enabled = false;

            if (listBox1.SelectedItem != null)
            {
                foreach (Point point in points)
                {
                    if (!listBox1.SelectedItem.ToString().Equals(point.ToString()))
                    {
                        listBox2.Items.Add(point);
                    }
                }
            }
        }

        private void listBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox2.SelectedItem != null)
            {
                connectbutton.Enabled = true;
            }
            else
            {
                connectbutton.Enabled = false;
            }
        }

        private void connectbutton_Click(object sender, EventArgs e)
        {
            string connectionstring =
                @"Data Source=127.0.0.1;Initial Catalog=coordinates;User ID=root;Password=root";

            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand command = connection.CreateCommand();
                command.CommandText =
                    "insert into point_connections (point_id, connected_to) values (@a, @b);";

                command.Parameters.AddWithValue("@a", point1id);
                command.Parameters.AddWithValue("@b", point2id);

                command.ExecuteNonQuery();
            }
        }

        private void preset_piramid_Click(object sender, EventArgs e)
        {
            clear();
            string query =
                @"
                insert into coordinatestable (id, x, y, z) values
                (1, 600, 600, 0),
                (2, 850, 850, 450),
                (3, 350, 350, 450),
                (4, 350, 850, 450),
                (5, 850, 350, 450);
                ";
            string query2 =
                @"
                insert into point_connections (point_id, connected_to) values
                (0, 2),
                (0, 3),
                (0, 1),
                (0, 4),
                (1, 3),
                (1, 4),
                (2, 4),
                (2, 3);
                ";

            string connectionstring =
                @"Data Source=127.0.0.1; Initial Catalog=coordinates; User ID=root; Password=root";
            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand cmd1 = new MySqlCommand(query, connection);
                cmd1.ExecuteNonQuery();

                MySqlCommand cmd2 = new MySqlCommand(query2, connection);
                cmd2.ExecuteNonQuery();
            }
        }

        private void preset_cube_Click(object sender, EventArgs e)
        {
            clear();
            string query =
                @"
                insert into coordinatestable (id, x, y, z) values
                (1, 350, 350, 0),
                (2, 850, 350, 0),
                (3, 850, 850, 0),
                (4, 350, 850, 0),

                (5, 350, 350, 500),
                (6, 850, 350, 500),
                (7, 850, 850, 500),
                (8, 350, 850, 500);
                ";
            string query2 =
                @"
                insert into point_connections (point_id, connected_to) values
                (1, 5),
                (1, 0),
                (4, 0),
                (4, 5),
                (4, 7),
                (0, 3),
                (2, 1),
                (2, 3),
                (2, 6),
                (5, 6),
                (7, 6),
                (7, 3);
                ";

            string connectionstring =
                @"Data Source=127.0.0.1; Initial Catalog=coordinates; User ID=root; Password=root";
            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand cmd1 = new MySqlCommand(query, connection);
                cmd1.ExecuteNonQuery();

                MySqlCommand cmd2 = new MySqlCommand(query2, connection);
                cmd2.ExecuteNonQuery();
            }
        }

        private void preset_dodecahedron_Click(object sender, EventArgs e)
        {
            clear();
            string query =
                @"
                insert into coordinatestable (id, x, y, z) values
                (1, 450, 450, 100),
                (2, 750, 450, 100),
                (3, 750, 750, 100),
                (4, 450, 750, 100),
                (5, 450, 450, 400),
                (6, 750, 450, 400),
                (7, 750, 750, 400),
                (8, 450, 750, 400),
                (9, 600, 507, 7), 
                (10, 600, 693, 7),
                (11, 600, 693, 493),
                (12, 600, 507, 493),
                (13, 507, 357, 250),
                (14, 693, 357, 250), 
                (15, 693, 843, 250),
                (16, 507, 843, 250),
                (17, 357, 600, 157),
                (18, 843, 600, 157),
                (19, 843, 600, 343), 
                (20, 357, 600, 343)
                ";
            string query2 =
                @"
                insert into point_connections (point_id, connected_to) values
                (0,8),
                (0,12),
                (0,16),
                (1,8), 
                (1,13),
                (1,17), 
                (2,9),
                (2,14), 
                (2,17),
                (3,9), 
                (3,15),
                (3,16),
                (4,11), 
                (4,12), 
                (4,19), 
                (5,11), 
                (5,13), 
                (5,18),
                (6,10), 
                (6,14), 
                (6,18), 
                (7,10), 
                (7,15), 
                (7,19), 
                (8,9), 
                (10,11),
                (12,13), 
                (14,15),
                (16,19), 
                (17,18);
                ";

            string connectionstring =
                @"Data Source=127.0.0.1; Initial Catalog=coordinates; User ID=root; Password=root";
            using (MySqlConnection connection = new MySqlConnection(connectionstring))
            {
                connection.Open();

                MySqlCommand cmd1 = new MySqlCommand(query, connection);
                cmd1.ExecuteNonQuery();

                MySqlCommand cmd2 = new MySqlCommand(query2, connection);
                cmd2.ExecuteNonQuery();
            }
        }
    }
}
