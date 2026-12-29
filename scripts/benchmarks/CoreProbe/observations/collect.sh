set -eu
cd /tmp
export HOME=/tmp DOTNET_CLI_HOME=/tmp
id=$1
case "$id" in
    EP_Search_*) repeats=80; queries="search-stacks search-jit" ;;
    EP_Binary_*) repeats=16; queries="binary-stacks binary-jit" ;;
    EP_Text_*) repeats=80; queries="text-stacks text-jit" ;;
    EP_P1_*) repeats=500; queries="jit callers" ;;
    *) echo "Unsupported case" >&2; exit 2 ;;
esac
case "$id" in *[!A-Za-z0-9_]*) exit 2 ;; esac
capture=/tmp/$id.nettrace
test ! -e "$capture"
/tools/dotnet-trace collect --profile dotnet-sampled-thread-time --providers 'Musoq-Observation-Probe:0xffff:5,Microsoft-Windows-DotNETRuntime:0x4004001C019:5,System.Threading.Tasks.TplEventSource:0xC3:5' -o "$capture" -- dotnet probe/CoreProbe.dll observations "$id" 100000 "/tmp/$id" "$repeats" > "$id.log" 2>&1
for query in quality markers allocations leaves gc contention workers $queries; do
 ./cli/Musoq run "/tmp/observations/$query.sql" --from-file --params-json "{\"capture\":\"$capture\"}" --format json > "$id.$query.json"
done
