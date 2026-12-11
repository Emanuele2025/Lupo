
using SkiaSharp;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using static System.Net.Mime.MediaTypeNames;

namespace Lupo
{
    public partial class Form1 : Form
    {
        //Dichiarazione API per impostare lo sfondo del Desktop.
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        private const int SPI_SETDESKWALLPAPER = 20;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDWININICHANGE = 0x02;
        //fine dichiarazione


        //Variabile per memorizzare il percorso dove salvare l'immagine scaricata
        private string percorsoCartella = string.Empty;


        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                //Rilevo il percorso
                percorsoCartella = RilevaPercorsoFileImpostazioni();

                if (!string.IsNullOrWhiteSpace(percorsoCartella))
                {
                    TxtPercorsoCartella.Text = percorsoCartella;
                }
                if (string.IsNullOrWhiteSpace(percorsoCartella))
                {
                    return;
                }

                var files = new DirectoryInfo(percorsoCartella).GetFiles()
                    .Select(file => new
                    {
                        NomeFile = file.Name,
                        DataCreazione = file.CreationTime
                    })
                    .Where(file => file.NomeFile.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(file => file.DataCreazione)
                    .ToList();

                List<string> fileNames = files.Select(f => f.NomeFile).ToList();
                lsbListaFile.DataSource = fileNames;

                // Se ci sono file, seleziona il primo e carica l'immagine
                if (fileNames.Count > 0)
                {
                    lsbListaFile.SelectedIndex = 0;
                    CaricaImmagineDaListBox();
                }
            }
            catch (DirectoryNotFoundException ex)
            {
                Utility.MessaggioErrore(Utility.Errore + ex.Message);
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(Utility.Errore + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private async void BtnScarica_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                if (TxtPercorsoCartella.Text.Trim() == "")
                {
                    Utility.MessaggioInfo("Impostare un percorso dove salvare l'immagine.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(percorsoCartella))
                {
                    percorsoCartella = TxtPercorsoCartella.Text.Trim();
                }

                await DownloadImmagine(TxtPercorsoCartella.Text.Trim());
                string cartella = percorsoCartella;
                var files = new DirectoryInfo(cartella).GetFiles()
                    .Select(file => new
                    {
                        NomeFile = file.Name,
                        DataCreazione = file.CreationTime
                    })
                    .Where(file => file.NomeFile.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(file => file.DataCreazione)
                    .ToList();

                List<string> fileNames = files.Select(f => f.NomeFile).ToList();
                lsbListaFile.DataSource = fileNames;

                // Se ci sono file, seleziona il primo e carica l'immagine
                if (fileNames.Count > 0)
                {
                    lsbListaFile.SelectedIndex = 0;
                    CaricaImmagineDaListBox();
                }
                if (!string.IsNullOrWhiteSpace(TxtPercorsoCartella.Text.Trim()) && TxtPercorsoCartella.Text != percorsoCartella)
                {

                    if (!Utility.MessaggioSiNo("Il percorso selezionato è diverso da quello precedente, si vuole salvare?"))
                    {
                        return;
                    }
                    else
                    {
                        percorsoCartella = TxtPercorsoCartella.Text.Trim();
                    }

                }
                if (!string.IsNullOrWhiteSpace(percorsoCartella))
                {
                    SalvaPercorso(percorsoCartella);
                }
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        #region Funzioni varie

        /// <summary>
        /// Metodo che salva il percorso nella cartella profilo utente.
        /// </summary>
        /// <param name="percorso"></param>
        private void SalvaPercorso(string percorso)
        {
            try
            {
                bool esito = new Configurazione().SalvaDati(percorso, DateTime.Now);
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
        }
        /// <summary>
        /// Effettua il download dell'immagine.
        /// </summary>
        /// <param name="percorsoSalvataggio">Percorso dove salvare il file immagine da scaricare</param>
        /// <returns></returns>
        static async Task DownloadImmagine(string percorsoSalvataggio)
        {
            //Percorso di Bing dove estrapolare l'immagine
            string bingApiUrl = "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=1&mkt=it-IT";

            //Richiesta http
            using HttpClient client = new HttpClient();

            try
            {
                //Rilevo codice html per la gestione JSON
                string json = await client.GetStringAsync(bingApiUrl);

                //Estraggo il nome dell'immagine ed il percorso dell'immagine bing
                using JsonDocument doc = JsonDocument.Parse(json);
                string urlBase = doc.RootElement
                    .GetProperty("images")[0]
                    .GetProperty("urlbase")
                    .GetString();

                //Nome del file da salvare
                string nomeFile = urlBase?.Split(".").Length > 1 ? urlBase.Split(".")[1] : urlBase;
                //rileva il sito preciso con l'immagine
                string imageUrl = $"https://www.bing.com{urlBase}_1920x1080.webp";
                nomeFile = percorsoSalvataggio + "\\" + nomeFile + ".webp";

                //Scarico l'immagine in array di byte
                byte[] imageBytes = await client.GetByteArrayAsync(imageUrl);
                await File.WriteAllBytesAsync(nomeFile, imageBytes);

                Utility.MessaggioInfo("File salvato con successo.");
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
        }

        /// <summary>
        /// Rileva dalle impsostazioni il percorso dell'ultimo salvataggio
        /// </summary>
        /// <returns></returns>
        private string RilevaPercorsoFileImpostazioni()
        {
            string percorsoRilevato = "";
            try
            {
                percorsoRilevato = new Configurazione().OttieniPercorso().PercorsoFile;
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(Utility.Errore + ex.Message);
            }
            return percorsoRilevato;
        }

        /// <summary>
        /// Funzione per caricare l'immagine di tipo webp nel controllo PictureBox
        /// </summary>
        private void CaricaImmagineDaListBox()
        {
            string nomeFile = lsbListaFile.SelectedItem?.ToString() ?? "";
            if (!string.IsNullOrWhiteSpace(nomeFile))
            {
                string percorso = Path.Combine(percorsoCartella, nomeFile);
                using (var data = File.OpenRead(percorso))
                {
                    //Creo un oggetto skiaBitmap dallo stream dati
                    var skiaBitmap = SKBitmap.Decode(data);

                    //Converto SKBitmap in System.Drawing.Image
                    using (var ms = new MemoryStream())
                    {
                        //Imposto nel MemoryStream l'oggetto  SKBitmap come PNG 
                        using (var skiaImage = SKImage.FromBitmap(skiaBitmap))
                        {
                            skiaImage.Encode(SKEncodedImageFormat.Png, 100).SaveTo(ms);
                        }
                        ms.Position = 0; // Reset stream position
                        //Visualizzo l'immagine nel PictureBox
                        pcbAnteprima.Image = System.Drawing.Image.FromStream(ms);
                    }
                }
            }
        }
        #endregion

        private void BtnCercaCartella_Click(object sender, EventArgs e)
        {
            try
            {
                //Apro la finestra di dialogo per la selezione della cartella
                using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
                {
                    folderBrowserDialog.Description = "Seleziona la cartella di destinazione per salvare l'immagine di bing";
                    if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                    {
                        // Imposto il percorso selezionato nella casella di testo
                        TxtPercorsoCartella.Text = folderBrowserDialog.SelectedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
        }
        private void lsbListaFile_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                CaricaImmagineDaListBox();
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
        }

        private void mniImpostaComeSfondo_Click(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                if (lsbListaFile.SelectedIndex < 0)
                {
                    Utility.MessaggioInfo("Selezionare un file.");
                    return;
                }
                if (lsbListaFile.SelectedItem != null)
                {
                    string nomeFileSelezionato = lsbListaFile.SelectedItem?.ToString() ?? "";
                    string percorsoFileImmagine = Path.Combine(percorsoCartella, nomeFileSelezionato);
                    bool risultato = SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, percorsoFileImmagine, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);
                    if (!risultato)
                    {
                        throw new Exception("Impossibile impostare l'immagine come sfondo del desktop.");
                    }
                    if (risultato)
                    {
                        Utility.MessaggioInfo("Immagine impostata come sfondo.");
                    }
                }

            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }
        private void cmsMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = (pcbAnteprima.Image == null);
        }

        private void mniEsci_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void MniInformazioni_Click(object sender, EventArgs e)
        {
            Form2 info = new Form2();
            info.ShowDialog();
        }

        private void apriCartellaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                if (lsbListaFile.SelectedItem == null)
                    return;

                if (lsbListaFile.Items.Count == 0)
                {
                    Utility.MessaggioInfo("Nessun file presente nella lista.");
                    return;
                }
                if (lsbListaFile.SelectedItem != null)
                {
                    string percorsoFileDaAprire = Path.Combine(percorsoCartella, lsbListaFile.SelectedItem?.ToString() ?? "");
                    if (!File.Exists(percorsoFileDaAprire))
                    {
                        return;
                    }
                    string argument = "/select, \"" + percorsoFileDaAprire + "\"";

                    Process.Start("explorer.exe", argument);
                }
            }
            catch (Exception ex)
            {
                Utility.MessaggioErrore(ex.Message);
            }
        }
    }
}
