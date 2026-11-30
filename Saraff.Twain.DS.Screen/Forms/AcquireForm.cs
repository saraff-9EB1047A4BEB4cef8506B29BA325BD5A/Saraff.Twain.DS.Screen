using System;
using System.Windows.Forms;
using Saraff.Twain.DS.Screen.Capabilities;

namespace Saraff.Twain.DS.Screen.Forms {

    internal sealed partial class AcquireForm : Form {
        private bool _initializing;

        public AcquireForm() {
            this.InitializeComponent();
        }

        protected override void OnLoad(EventArgs e) {
            base.OnLoad(e);

            this._initializing = true;
            try {
                var _xdpi = this.DS[TwCap.XResolution] as XResolutionDataSourceCapability;
                if(_xdpi == null) {
                    throw new InvalidOperationException("XResolution capability is not available.");
                }

                this.resolutionBindingSource.DataSource = _xdpi.XResolutionValues;
                this.resolutionBindingSource.Position = Math.Max(0, this.resolutionBindingSource.IndexOf(_xdpi.Value));
                this.resolutionBindingSource.CurrentChanged += this._ResolutionCurrentChanged;

                var _pixelType = (TwPixelType)this.DS[TwCap.IPixelType].Value;
                this.pixelTypeBindingSource.DataSource = new[] { _pixelType };
                this.pixelTypeBindingSource.Position = Math.Max(0, this.pixelTypeBindingSource.IndexOf(_pixelType));
                this.pixelTypeBindingSource.CurrentChanged += this._PixelTypeCurrentChanged;

                this.feederCheckBox.Checked = (bool)this.DS[TwCap.FeederEnabled].Value;
                this.xferCountNumericUpDown.Value = Math.Min(
                    this.xferCountNumericUpDown.Maximum,
                    Math.Max(this.xferCountNumericUpDown.Minimum, Math.Abs((int)(short)this.DS[TwCap.XferCount].Value)));

                var _depth = this.DS[TwCap.BitDepth] as BitDepthDataSourceCapability;
                if(_depth == null) {
                    throw new InvalidOperationException("BitDepth capability is not available.");
                }

                this.bitDepthBindingSource.DataSource = _depth.BitDepthValues;
                this.bitDepthBindingSource.Position = Math.Max(0, this.bitDepthBindingSource.IndexOf(_depth.Value));
                this.bitDepthBindingSource.CurrentChanged += this._BitDepthCurrentChanged;
            } catch(Exception ex) {
                this.Log?.Write(ex);
                MessageBox.Show(this, "Failed to initialize the screen data source UI." + Environment.NewLine + ex.Message,
                    "Saraff Screen DS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            } finally {
                this._initializing = false;
            }

            this.xferCountNumericUpDown.Enabled = this.feederCheckBox.Checked;
            this.SyncFeederCount();
        }

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        [IoC.ServiceRequired]
        public IDataSource DataSource { get; set; }

        private DataSource DS => this.DataSource as DataSource;

        private void OnAcquireRequired(EventArgs e) => this.AcquireCallback?.Invoke(this, e);

        private void _AcquireClick(object sender, EventArgs e) {
            try {
                this.OnAcquireRequired(EventArgs.Empty);
            } catch(Exception ex) {
                this.Log?.Write(ex);
                MessageBox.Show(this, "Acquisition failed." + Environment.NewLine + ex.Message,
                    "Saraff Screen DS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void _FeederCheckedChanged(object sender, EventArgs e) {
            try {
                this.xferCountNumericUpDown.Enabled = this.feederCheckBox.Checked;
                if(!this._initializing) {
                    this.DS[TwCap.FeederEnabled].Value = this.feederCheckBox.Checked;
                    this.SyncFeederCount();
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _ResolutionCurrentChanged(object sender, EventArgs e) {
            if(this._initializing) {
                return;
            }

            try {
                var _dpi = (float)this.resolutionBindingSource.Current;
                this.DS[TwCap.XResolution].Value = _dpi;
                this.DS[TwCap.YResolution].Value = _dpi;
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _BitDepthCurrentChanged(object sender, EventArgs e) {
            if(this._initializing) {
                return;
            }

            try {
                this.DS[TwCap.BitDepth].Value = (ushort)this.bitDepthBindingSource.Current;
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _PixelTypeCurrentChanged(object sender, EventArgs e) {
            if(this._initializing) {
                return;
            }

            try {
                this.DS[TwCap.IPixelType].Value = (TwPixelType)this.pixelTypeBindingSource.Current;
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _XferCountValueChanged(object sender, EventArgs e) {
            if(this._initializing) {
                return;
            }

            this.SyncFeederCount();
        }

        private void SyncFeederCount() {
            try {
                this.DS[FeederXferCountDataSourceCapability.CapId].Value = (short)this.xferCountNumericUpDown.Value;
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        public event EventHandler AcquireCallback;

        public bool AcquisitionEnabled {
            get => this.acquireButton.Enabled;
            set => this.acquireButton.Enabled = value;
        }
    }
}
