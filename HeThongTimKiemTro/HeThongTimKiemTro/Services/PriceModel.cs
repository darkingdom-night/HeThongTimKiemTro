using HeThongTimKiemTro.Data;
namespace HeThongTimKiemTro.Services;

// Both estimators learn from database rows. Prices are represented in millions of VND.
public sealed class PriceModel(Database db)
{
    record Sample(double[] X,double Y);
    record Snapshot(string[] Wards,string[] Types,double[] W,double[] Means,double[] Scales,Sample[] Train,Sample[] Test,DateTime TrainedAt);
    private readonly object gate=new();
    private Snapshot? current;
    private static double Dot(double[] a,double[] b)=>a.Zip(b,(x,y)=>x*y).Sum();
    private static double[] Features(string ward,string type,double area,int utilities,string[] wards,string[] types)
        => [area,utilities,..wards.Select(w=>w==ward?1d:0d),..types.Select(t=>t==type?1d:0d)];
    private static double[] Normalize(double[] x,double[] means,double[] scales)=>x.Select((v,i)=>(v-means[i])/scales[i]).ToArray();
    private static double Linear(Snapshot s,double[] x)=>s.W[0]+Dot(s.W.Skip(1).ToArray(),x);
    private static double Knn(Snapshot s,double[] x)=>s.Train.OrderBy(r=>r.X.Zip(x,(a,b)=>(a-b)*(a-b)).Sum()).Take(5).Average(r=>r.Y);
    private static object Score(Sample[] test,Func<double[],double> predict){
        double mean=test.Average(a=>a.Y);var errors=test.Select(a=>predict(a.X)-a.Y).ToArray();double sse=errors.Sum(e=>e*e);double total=test.Sum(a=>(a.Y-mean)*(a.Y-mean));
        return new {mae=Math.Round(errors.Average(e=>Math.Abs(e))*1000000),rmse=Math.Round(Math.Sqrt(sse/test.Length)*1000000),r2=total>0?Math.Round(1-sse/total,4):0};
    }
    private Snapshot Fit(){
        var data=db.All(@"SELECT p.maPhongTro,p.maPhuongXa,p.maLoaiPhong,p.dienTich,p.giaThue,(SELECT COUNT(*) FROM PhongTro_TienIch pt WHERE pt.maPhongTro=p.maPhongTro) AS soTienIch FROM PhongTro p WHERE p.giaThue>0 AND p.dienTich>0 ORDER BY p.maPhongTro");
        if(data.Count<20)throw new ApiFault(409,"Cần ít nhất 20 phòng có giá và diện tích để huấn luyện mô hình.");
        var wards=data.Select(r=>Convert.ToString(r["maPhuongXa"])!).Distinct().Order().ToArray();
        var types=data.Select(r=>Convert.ToString(r["maLoaiPhong"])!).Distinct().Order().ToArray();
        var rng=new Random(42);
        var samples=data.Select(r=>new Sample(Features(Convert.ToString(r["maPhuongXa"])!,Convert.ToString(r["maLoaiPhong"])!,Convert.ToDouble(r["dienTich"]),Convert.ToInt32(r["soTienIch"]),wards,types),Convert.ToDouble(r["giaThue"])/1000000d)).OrderBy(_=>rng.Next()).ToArray();
        int n=(int)(samples.Length*.8);var rawTrain=samples.Take(n).ToArray();var rawTest=samples.Skip(n).ToArray();
        int dim=rawTrain[0].X.Length;
        double[] means=Enumerable.Range(0,dim).Select(i=>rawTrain.Average(r=>r.X[i])).ToArray();
        double[] scales=Enumerable.Range(0,dim).Select(i=>Math.Max(.00001,Math.Sqrt(rawTrain.Average(r=>Math.Pow(r.X[i]-means[i],2))))).ToArray();
        var train=rawTrain.Select(r=>new Sample(Normalize(r.X,means,scales),r.Y)).ToArray();var test=rawTest.Select(r=>new Sample(Normalize(r.X,means,scales),r.Y)).ToArray();
        double[] w=new double[dim+1];
        // Ridge regression trained by full-batch gradient descent; L2 regularization except intercept.
        for(int epoch=0;epoch<1600;epoch++){
            double[] gradient=new double[w.Length];
            foreach(var sample in train){
                double e=w[0]+Dot(w.Skip(1).ToArray(),sample.X)-sample.Y;
                gradient[0]+=e;for(int j=1;j<w.Length;j++)gradient[j]+=e*sample.X[j-1];
            }
            for(int j=0;j<w.Length;j++)w[j]-=.025*(gradient[j]/n+(j==0?0:.005*w[j]));
        }
        return new Snapshot(wards,types,w,means,scales,train,test,Database.Now());
    }
    private Snapshot Get(){lock(gate){return current??=Fit();}}
    private static object Summary(Snapshot s)=>new{trainCount=s.Train.Length,testCount=s.Test.Length,trainedAt=s.TrainedAt,linearRegression=Score(s.Test,x=>Linear(s,x)),knnRegression=Score(s.Test,x=>Knn(s,x)),features=new[]{"Diện tích","Số tiện ích","Phường/xã (one-hot)","Loại phòng (one-hot)"},note="Giá VND/tháng. Dữ liệu cài sẵn là giả lập; không đại diện thị trường."};
    public object Metrics()=>Summary(Get());
    public object Train(){lock(gate){current=Fit();return Summary(current);}}
    public object Predict(PredictInput x){
        if(x.DienTich is <=0 or >1000||x.SoTienIch<0||x.SoTienIch>100)throw new ApiFault(400,"Diện tích hoặc tiện ích không hợp lệ.");
        var s=Get();if(!s.Wards.Contains(x.MaPhuongXa)||!s.Types.Contains(x.MaLoaiPhong))throw new ApiFault(400,"Khu vực hoặc loại phòng chưa có dữ liệu huấn luyện.");
        var z=Normalize(Features(x.MaPhuongXa,x.MaLoaiPhong,(double)x.DienTich,x.SoTienIch,s.Wards,s.Types),s.Means,s.Scales);
        double linear=Math.Max(0,Linear(s,z))*1000000,knn=Math.Max(0,Knn(s,z))*1000000;
        return new{linearRegression=Math.Round(linear/10000)*10000,knnRegression=Math.Round(knn/10000)*10000,metrics=Summary(s),note="Chỉ tham khảo; ngoài khoảng dữ liệu mẫu có thể dự báo kém."};
    }
}
