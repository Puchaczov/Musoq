set -eu
cd /tmp
export HOME=/tmp DOTNET_CLI_HOME=/tmp
id=$1
capture=/tmp/$id.nettrace
/tools/dotnet-trace collect --profile dotnet-sampled-thread-time --providers 'Musoq-Observation-Probe:0xffff:5,Microsoft-Windows-DotNETRuntime:0x4004001C019:5,System.Threading.Tasks.TplEventSource:0xC3:5' -o "$capture" -- dotnet probe/CoreProbe.dll observations "$id" 100000 "/tmp/$id" 500 > "$id.log" 2>&1
for query in quality markers allocations leaves gc jit contention callers workers; do
 ./cli/Musoq run "/tmp/observations/$query.sql" --from-file --params-json "{\"capture\":\"$capture\"}" --format json > "$id.$query.json"
done
