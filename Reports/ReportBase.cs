using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BarbershopWebApp.Reports
{
    public abstract class ReportBase<TRequest, TRow>
    {
        public string Title { get; protected set; } = "Report";
        public DateTime GeneratedAt { get; private set; }

        public async Task<List<TRow>> RunAsync(TRequest request)
        {
            GeneratedAt = DateTime.Now;
            return await GenerateAsync(request);
        }

        protected abstract Task<List<TRow>> GenerateAsync(TRequest request);
    }
}