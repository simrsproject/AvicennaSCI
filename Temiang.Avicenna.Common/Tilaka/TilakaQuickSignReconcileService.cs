using System;
using System.Collections.Generic;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaQuickSignReconcileService
    {
        private readonly ITilakaQuickSignRepository _repository;
        private readonly Service _service;
        private readonly ITilakaSignedFileDownloader _downloader;
        private readonly string _userId;
        private readonly ITilakaCasemixFileRepository _casemixRepository;

        public TilakaQuickSignReconcileService(
            ITilakaQuickSignRepository repository,
            Service service,
            ITilakaSignedFileDownloader downloader,
            string userId,
            ITilakaCasemixFileRepository casemixRepository = null)
        {
            _repository = repository;
            _service = service;
            _downloader = downloader;
            _userId = userId;
            _casemixRepository = casemixRepository;
        }

        public TilakaQuickSignReconcileResult Reconcile(int max)
        {
            if (max <= 0 || max > 50) max = 10;

            var result = new TilakaQuickSignReconcileResult();

            foreach (var record in _repository.FindPending(max))
            {
                result.Checked++;
                IList<TilakaQuickSignSignerRecord> signers = null;

                try
                {
                    var status = _service.CheckSignStatus(record.RequestID);
                    string message;
                    if (!_service.IsOk(status, out message))
                    {
                        MarkFailure(record, null, message);
                        result.Failed++;
                        result.Messages.Add(Truncate(record.RequestID + ": " + message, 1000));
                        continue;
                    }

                    signers = _repository.LoadSigners(record.QuickSignRequestID);
                    var changed = ApplySigningStatus(record, signers, status);
                    var state = TilakaQuickSignState.Evaluate(record, signers);

                    if (state == TilakaQuickSignConstant.RequestStatus.Completed)
                    {
                        if (string.IsNullOrWhiteSpace(record.SignedFilePath))
                        {
                            var url = FirstSignedUrl(signers);
                            if (string.IsNullOrWhiteSpace(url))
                            {
                                record.Status = TilakaQuickSignConstant.RequestStatus.InProgress;
                                record.IsActive = true;
                                MarkFailure(record, signers,
                                    "Presigned URL dokumen bertanda tangan tidak tersedia.");
                                result.Failed++;
                                result.Messages.Add(Truncate(record.RequestID +
                                    ": presigned URL dokumen bertanda tangan tidak tersedia.", 1000));
                                continue;
                            }

                            if (_downloader == null)
                            {
                                record.Status = TilakaQuickSignConstant.RequestStatus.InProgress;
                                record.IsActive = true;
                                MarkFailure(record, signers,
                                    "Downloader dokumen bertanda tangan tidak tersedia.");
                                result.Failed++;
                                result.Messages.Add(Truncate(record.RequestID +
                                    ": downloader dokumen bertanda tangan tidak tersedia.", 1000));
                                continue;
                            }

                            try
                            {
                                var casemix = record.CasemixFileID.HasValue
                                              && _casemixRepository != null
                                    ? _casemixRepository.FindByID(record.CasemixFileID.Value)
                                    : null;

                                record.SignedFilePath = _downloader.Download(
                                    record.RequestID,
                                    record.FileName,
                                    url,
                                    casemix == null ? null : casemix.FilePath);
                            }
                            catch (Exception ex)
                            {
                                record.Status = TilakaQuickSignConstant.RequestStatus.InProgress;
                                record.IsActive = true;
                                MarkFailure(record, signers,
                                    "Gagal mengunduh dokumen bertanda tangan: " + ex.Message);
                                result.Failed++;
                                result.Messages.Add(Truncate(record.RequestID +
                                    ": gagal mengunduh dokumen bertanda tangan: " + ex.Message, 1000));
                                continue;
                            }
                        }

                        if (record.CasemixFileID.HasValue && _casemixRepository != null
                            && !string.IsNullOrWhiteSpace(record.SignedFilePath))
                        {
                            _casemixRepository.UpdateDownloadPath(
                                record.CasemixFileID.Value,
                                record.QuickSignRequestID,
                                record.SignedFilePath);
                        }

                        record.Status = TilakaQuickSignConstant.RequestStatus.Completed;
                        record.IsActive = false;
                        record.CompletedDateTime = DateTime.Now;
                        changed = true;
                    }
                    else if (state == TilakaQuickSignConstant.RequestStatus.Failed)
                    {
                        record.Status = TilakaQuickSignConstant.RequestStatus.Failed;
                        record.IsActive = false;
                        record.CompletedDateTime = DateTime.Now;
                        changed = true;
                    }
                    else
                    {
                        record.Status = TilakaQuickSignConstant.RequestStatus.InProgress;
                        record.IsActive = true;
                    }

                    record.LastUpdateByUserID = _userId;
                    _repository.Save(record, signers);
                    if (changed) result.Changed++;
                }
                catch (Exception ex)
                {
                    MarkFailure(record, signers, ex.Message);
                    result.Failed++;
                    result.Messages.Add(Truncate(record.RequestID + ": " + ex.Message, 1000));
                }
            }

            return result;
        }

        private void MarkFailure(TilakaQuickSignRecord record,
            IList<TilakaQuickSignSignerRecord> signers, string message)
        {
            record.ErrorMessage = Truncate(message, 1000);
            record.LastUpdateByUserID = _userId;

            try
            {
                _repository.Save(record, signers);
            }
            catch
            {
                // Kegagalan menyimpan tidak boleh menghentikan batch.
            }
        }

        private bool ApplySigningStatus(TilakaQuickSignRecord record,
            IList<TilakaQuickSignSignerRecord> signers, QuickSignStatusResponse status)
        {
            var changed = false;

            if (status.Status != null)
            {
                foreach (var item in status.Status)
                {
                    foreach (var signer in signers)
                    {
                        if (signer.Sequence != item.Sequence
                            && !string.Equals(signer.UserIdentifier, item.UserIdentifier,
                                StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (!TilakaQuickSignState.CanApplySignerStatus(signer.Status, item.Status))
                            continue;

                        if (!string.Equals(signer.Status, item.Status, StringComparison.Ordinal))
                            changed = true;

                        signer.Status = item.Status;
                        signer.NumSignatures = item.NumSignatures ?? signer.NumSignatures;
                        signer.NumSignaturesDone = item.NumSignaturesDone ?? signer.NumSignaturesDone;
                        signer.LastCheckedDateTime = DateTime.Now;
                        signer.LastUpdateByUserID = _userId;
                    }
                }
            }

            if (status.ListPdf != null)
            {
                var url = string.Empty;
                foreach (var pdf in status.ListPdf)
                {
                    if (string.IsNullOrWhiteSpace(pdf.PresignedUrl)) continue;
                    url = pdf.PresignedUrl;
                }

                if (!string.IsNullOrWhiteSpace(url))
                {
                    foreach (var signer in signers) signer.SignedUrl = url;
                }
            }

            if (!string.IsNullOrWhiteSpace(record.ErrorMessage))
            {
                record.ErrorMessage = null;
                changed = true;
            }

            return changed;
        }

        private static string FirstSignedUrl(IList<TilakaQuickSignSignerRecord> signers)
        {
            foreach (var signer in signers)
                if (!string.IsNullOrWhiteSpace(signer.SignedUrl)) return signer.SignedUrl;
            return null;
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
            return value.Substring(0, maxLength);
        }
    }
}
