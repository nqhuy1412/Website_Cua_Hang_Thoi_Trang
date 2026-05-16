using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity; 
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using webmvc.Models;

namespace webmvc.Controllers
{
    public class MenuHaiCapViewModel
    {
        public List<webmvc.Models.DANHMUC> DanhMucs { get; set; }
        public Dictionary<string, List<webmvc.Models.THUONGHIEU>> ThuongHieuTheoDM { get; set; }
    }

    public class HomeController : Controller
    {
        DO_AN_GIOVANNIEntities5 DATA = new DO_AN_GIOVANNIEntities5();

        public ActionResult Index()
        {
            List<SANPHAM> DSSP = DATA.SANPHAMs.ToList();
            return View(DSSP);
        }

        public ActionResult MENU_HaiCap()
        {
            var dsDm = DATA.DANHMUCs.ToList();
            var thuongHieuTheoDM = new Dictionary<string, List<THUONGHIEU>>();

            foreach (var dm in dsDm)
            {
                var maTHList = DATA.SANPHAMs
                                   .Where(s => s.MaDM.Trim() == dm.MaDM.Trim())
                                   .Select(s => s.MaTH)
                                   .Distinct()
                                   .ToList();

                var dsTh = DATA.THUONGHIEUx
                               .Where(th => maTHList.Contains(th.MaTH))
                               .ToList();

                thuongHieuTheoDM.Add(dm.TenDM.Trim(), dsTh);
            }

            var viewModel = new MenuHaiCapViewModel
            {
                DanhMucs = dsDm,
                ThuongHieuTheoDM = thuongHieuTheoDM
            };
            ViewBag.CurrentDanhMuc = Request["danhMuc"];

            return View(viewModel);
        }

        public ActionResult LocSanPham(string thuongHieu, string danhMuc)
        {
            var dsSanPham = DATA.SANPHAMs.AsQueryable();
            if (!string.IsNullOrEmpty(thuongHieu))
            {
                dsSanPham = dsSanPham.Where(s => s.THUONGHIEU.TenTH.Trim() == thuongHieu.Trim());
            }
            if (!string.IsNullOrEmpty(danhMuc))
            {
                string maDM = DATA.DANHMUCs
                                  .Where(dm => dm.TenDM.Trim() == danhMuc.Trim())
                                  .Select(dm => dm.MaDM)
                                  .FirstOrDefault();

                if (!string.IsNullOrEmpty(maDM))
                {
                    dsSanPham = dsSanPham.Where(s => s.MaDM.Trim() == maDM);
                }
            }
            ViewBag.CurrentDanhMuc = danhMuc;
            ViewBag.CurrentThuongHieu = thuongHieu;

            return View("Index", dsSanPham.ToList());
        }

        public ActionResult XemChiTiet(string masp)
        {
            if (string.IsNullOrEmpty(masp)) return HttpNotFound();

            SANPHAM sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP.Trim() == masp.Trim());
            if (sp == null) return HttpNotFound();

            List<SANPHAM> dsth = DATA.SANPHAMs.Where(s => s.MaTH == sp.MaTH).Take(6).ToList();
            ViewBag.th = dsth;
            return View(sp);
        }

        public ActionResult DangKi()
        {
            return View(new KHACHHANG());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKi(KHACHHANG khachHangMoi)
        {
            if (ModelState.IsValid)
            {
                if (DATA.KHACHHANGs.Any(kh => kh.TaiKhoan.Trim() == khachHangMoi.TaiKhoan.Trim()))
                {
                    ModelState.AddModelError("TaiKhoan", "Tài khoản này đã tồn tại.");
                    return View(khachHangMoi);
                }

                string maKHMoi = "";
                try
                {
                    int maxNumber = 0;
                    var existingNumbers = DATA.KHACHHANGs.AsEnumerable()
                        .Where(kh => kh.MaKH != null && kh.MaKH.Trim().StartsWith("KH") && kh.MaKH.Trim().Length > 2)
                        .Select(kh =>
                        {
                            int number; 
                            if (int.TryParse(kh.MaKH.Trim().Substring(2), out number))
                            {
                                return number;
                            }
                            return 0; 
                        })
                        .Where(n => n > 0) 
                        .ToList();

                    if (existingNumbers.Any())
                    {
                        maxNumber = existingNumbers.Max(); 
                    }

                    int soTiepTheo = maxNumber + 1;
                    maKHMoi = "KH" + soTiepTheo.ToString("D3"); 


                    khachHangMoi.MaKH = maKHMoi;
                    khachHangMoi.DienThoai = khachHangMoi.DienThoai != null ? khachHangMoi.DienThoai : "";
                    khachHangMoi.MatKhau = khachHangMoi.MatKhau != null ? khachHangMoi.MatKhau : "";
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi hệ thống khi tạo Mã Khách Hàng. Chi tiết: " + ex.Message);
                    return View(khachHangMoi);
                }

                try
                {
                    DATA.KHACHHANGs.Add(khachHangMoi);
                    DATA.SaveChanges();
                    TempData["ThongBao"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                    return RedirectToAction("DangNhap", "Home");
                }
                catch (Exception ex)
                {
                    string innerMsg = "";
                    if (ex.InnerException != null && ex.InnerException.InnerException != null)
                    {
                        innerMsg = ex.InnerException.InnerException.Message;
                    }
                    else
                    {
                        innerMsg = ex.Message;
                    }
                    ModelState.AddModelError("", "Lỗi hệ thống khi lưu dữ liệu. Chi tiết: " + innerMsg);
                }
            }

            return View(khachHangMoi);
        }

        public ActionResult DangNhap()
        {
            return View();
        }

        [HttpPost]
        public ActionResult DangNhap(string TaiKhoan, string MatKhau)
        {
            var admin = DATA.ADMINs.FirstOrDefault(a => a.TaiKhoan == TaiKhoan && a.MatKhau == MatKhau);
            if (admin != null)
            {
                Session["TaiKhoan"] = admin.TenAdmin;
                Session["VaiTro"] = "Admin";
                Session["TenDangNhap"] = admin.TenAdmin;
                Session["LoaiTK"] = "AD";
                return RedirectToAction("Index");
            }

            var kh = DATA.KHACHHANGs.FirstOrDefault(u => u.TaiKhoan == TaiKhoan && u.MatKhau == MatKhau);
            if (kh != null)
            {
                Session["TaiKhoan"] = kh.HoTen;
                Session["MaKH"] = kh.MaKH;
                Session["VaiTro"] = "User";
                Session["TenDangNhap"] = kh.HoTen;
                Session["LoaiTK"] = "KH";
                return RedirectToAction("Index");
            }

            ViewBag.ThongBao = "Sai tài khoản hoặc mật khẩu!";
            return View();
        }

        public ActionResult DangXuat()
        {
            Session.Clear();
            return RedirectToAction("Index");
        }

        public ActionResult TimKiem(string tuKhoa)
        {
            if (string.IsNullOrEmpty(tuKhoa))
            {
                ViewBag.ThongBao = "Vui lòng nhập từ khóa tìm kiếm!";
                return View(new List<SANPHAM>());
            }

            var kq = DATA.SANPHAMs
                         .Where(sp => sp.TenSP.Contains(tuKhoa))
                         .ToList();

            if (kq.Count == 0)
            {
                ViewBag.ThongBao = "Không tìm thấy sản phẩm nào.";
            }
            else
            {
                ViewBag.ThongBao = "Kết quả tìm kiếm: ";
            }

            return View(kq);
        }

        public ActionResult QuanLySanPham()
        {
            var ds = DATA.SANPHAMs.ToList();
            return View(ds);
        }

        public ActionResult ThemMoiSanPham()
        {
            ViewBag.MaDM = new SelectList(DATA.DANHMUCs, "MaDM", "TenDM");
            ViewBag.MaTH = new SelectList(DATA.THUONGHIEUx, "MaTH", "TenTH");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemMoiSanPham(SANPHAM sp, HttpPostedFileBase fileUpload)
        {
            var lastSP = DATA.SANPHAMs.OrderByDescending(x => x.MaSP).FirstOrDefault();
            int nextId = 1;

            if (lastSP != null)
            {
                string numberPart = lastSP.MaSP.Trim().Substring(2);
                int currentMax;
                if (int.TryParse(numberPart, out currentMax))
                {
                    nextId = currentMax + 1;
                }
            }

            sp.MaSP = "SP" + nextId.ToString("00");

            ModelState.Remove("MaSP");

            if (fileUpload != null && fileUpload.ContentLength > 0)
            {
                string extension = Path.GetExtension(fileUpload.FileName);
                string fileName = sp.MaSP + extension;
                string path = Path.Combine(Server.MapPath("~/Content/HINHANH/"), fileName);

                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }

                fileUpload.SaveAs(path);
                sp.AnhBia = fileName;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    DATA.SANPHAMs.Add(sp);
                    DATA.SaveChanges();
                    TempData["ThongBao"] = "Thêm sản phẩm thành công!";
                    return RedirectToAction("QuanLySanPham");
                }
                catch (Exception ex)
                {
                    ViewBag.ThongBao = "LỖI LƯU DỮ LIỆU: " + ex.Message;
                    if (ex.InnerException != null)
                    {
                        ViewBag.ThongBao += " (Chi tiết: " + ex.InnerException.Message + ")";
                    }
                }
            }
            else
            {
                ViewBag.ThongBao = "Vui lòng kiểm tra lại thông tin nhập vào!";
            }
            ViewBag.MaDM = new SelectList(DATA.DANHMUCs, "MaDM", "TenDM", sp.MaDM);
            ViewBag.MaTH = new SelectList(DATA.THUONGHIEUx, "MaTH", "TenTH", sp.MaTH);
            return View(sp);
        }

        public ActionResult SuaSanPham(string masp)
        {
            if (masp == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }
            SANPHAM sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP.Trim() == masp.Trim());
            if (sp == null)
            {
                return HttpNotFound();
            }
            ViewBag.MaDM = new SelectList(DATA.DANHMUCs, "MaDM", "TenDM", sp.MaDM);
            ViewBag.MaTH = new SelectList(DATA.THUONGHIEUx, "MaTH", "TenTH", sp.MaTH);

            return View(sp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaSanPham(SANPHAM sp, HttpPostedFileBase fileUpload)
        {
            if (ModelState.IsValid)
            {
                if (fileUpload != null && fileUpload.ContentLength > 0)
                {
                    string fileName = Path.GetFileName(fileUpload.FileName);
                    string path = Path.Combine(Server.MapPath("~/Content/HINHANH/"), fileName);
                    fileUpload.SaveAs(path);
                    sp.AnhBia = fileName;
                }

                DATA.Entry(sp).State = EntityState.Modified;
                DATA.SaveChanges();
                return RedirectToAction("QuanLySanPham");
            }

            ViewBag.MaDM = new SelectList(DATA.DANHMUCs, "MaDM", "TenDM", sp.MaDM);
            ViewBag.MaTH = new SelectList(DATA.THUONGHIEUx, "MaTH", "TenTH", sp.MaTH);
            return View(sp);
        }

        public ActionResult XoaSanPham(string masp)
        {
            if (masp == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }

            SANPHAM sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP.Trim() == masp.Trim());

            if (sp == null)
            {
                return HttpNotFound();
            }
            return View(sp);
        }

        [HttpPost, ActionName("XoaSanPham")]
        [ValidateAntiForgeryToken]
        public ActionResult XoaSanPhamConfirmed(string masp)
        {
            SANPHAM sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP.Trim() == masp.Trim());

            if (sp == null)
            {
                return HttpNotFound();
            }

            bool daCoDonHang = DATA.DONHANGs.Any(dh => dh.MaSP == sp.MaSP);
            if (daCoDonHang)
            {
                TempData["ThongBao"] = "⚠️ Không thể xóa! Sản phẩm này đã tồn tại trong lịch sử đơn hàng.";
                return RedirectToAction("QuanLySanPham");
            }

            var danhSachBienThe = DATA.BIENTHEs.Where(bt => bt.MaSP == sp.MaSP).ToList();
            foreach (var bt in danhSachBienThe)
            {
                DATA.BIENTHEs.Remove(bt);
            }

            if (!string.IsNullOrEmpty(sp.AnhBia))
            {
                string path = Path.Combine(Server.MapPath("~/Content/HINHANH/"), sp.AnhBia);
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }

            DATA.SANPHAMs.Remove(sp);
            DATA.SaveChanges();

            TempData["ThongBao"] = "Xóa sản phẩm thành công!";
            return RedirectToAction("QuanLySanPham");
        }

        public ActionResult MuaHang(string masp)
        {
            if (Session["TaiKhoan"] == null || Session["VaiTro"] == null || Session["VaiTro"].ToString() != "User")
            {
                TempData["ThongBao"] = "⚠️ Bạn cần đăng nhập tài khoản khách hàng để mua hàng!";
                return RedirectToAction("DangNhap", "Home");
            }
            var sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP == masp);
            if (sp == null) return HttpNotFound();

            string maKH = Session["MaKH"] != null ? Session["MaKH"].ToString() : null;
            var kh = DATA.KHACHHANGs.FirstOrDefault(k => k.MaKH == maKH);

            List<string> dsSize = new List<string> { "S", "M", "L", "XL", "XXL", "XXXL" };
            ViewBag.DanhSachSize = new SelectList(dsSize);
            ViewBag.KhachHang = kh;
            return View(sp);
        }

        [HttpPost]
        public ActionResult MuaHang(string masp, string soluong, string sdt, string diachi)
        {
            if (Session["MaKH"] == null || Session["VaiTro"] == null || Session["VaiTro"].ToString() != "User")
            {
                TempData["ThongBao"] = "⚠️ Bạn cần đăng nhập tài khoản khách hàng để hoàn tất mua hàng!";
                return RedirectToAction("DangNhap", "Home");
            }

            var sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP == masp);
            if (sp == null) return HttpNotFound();


            string maKH = Session["MaKH"] != null ? Session["MaKH"].ToString() : null;
            string hoTen = Session["TaiKhoan"] != null ? Session["TaiKhoan"].ToString() : "Khách lạ";

            int soLuong;
            if (!int.TryParse(soluong, out soLuong) || soLuong <= 0)
            {
                TempData["ThongBao"] = "Số lượng không hợp lệ.";
                return RedirectToAction("XemChiTiet", new { masp = masp });
            }

            decimal gia = sp.GiaGiam.HasValue ? sp.GiaGiam.Value : sp.GiaGoc.Value;
            decimal tongTien = gia * soLuong;

            var dh = new DONHANG
            {
                MaKH = maKH,       
                HoTen = hoTen,
                SDT = sdt,
                DiaChi = diachi,
                NgayDat = DateTime.Now,
                TongTien = tongTien,
                PhiVanChuyen = 0,
                MaSP = sp.MaSP   
            };

            DATA.DONHANGs.Add(dh);
            DATA.SaveChanges();

            var ctdh = new CHITIETDONHANG
            {
                MaDonHang = dh.MaDonHang,
                MaSP = sp.MaSP,
                SoLuong = soLuong,
                DonGia = gia
            };

            DATA.CHITIETDONHANGs.Add(ctdh);
            DATA.SaveChanges();

            TempData["ThongBao"] = string.Format("🎉 Mua thành công {0} sản phẩm '{1}' — Tổng tiền: {2:N0}₫", soLuong, sp.TenSP, tongTien);

            return RedirectToAction("Index");
        }

        public ActionResult GioHang()
        {
            List<string> gioHang = Session["GioHang"] as List<string>;
            if (gioHang == null) gioHang = new List<string>();

            var ds = DATA.SANPHAMs.Where(sp => gioHang.Contains(sp.MaSP)).ToList();
            return View(ds);
        }

        [HttpPost]
        public ActionResult TinhTong(string[] chon)
        {
            decimal tong = 0;
            if (chon != null)
            {
                foreach (var ma in chon)
                {
                    var sp = DATA.SANPHAMs.FirstOrDefault(s => s.MaSP == ma);
                    if (sp != null)
                    {
                        tong += sp.GiaGiam.HasValue ? sp.GiaGiam.Value : sp.GiaGoc.Value;
                    }
                }
            }

            ViewBag.Tong = tong;

            List<string> gioHang = Session["GioHang"] as List<string>;
            if (gioHang == null) gioHang = new List<string>();

            var ds = DATA.SANPHAMs.Where(sp => gioHang.Contains(sp.MaSP)).ToList();

            return View("GioHang", ds);
        }

        public ActionResult YeuThich()
        {
            List<string> yeuThich = Session["YeuThich"] as List<string>;
            if (yeuThich == null) yeuThich = new List<string>();

            var ds = DATA.SANPHAMs.Where(sp => yeuThich.Contains(sp.MaSP)).ToList();
            return View(ds);
        }

        public ActionResult ThemGioHang(string masp)
        {
            if (Session["TaiKhoan"] == null || Session["VaiTro"] == null || Session["VaiTro"].ToString() != "User")
            {
                TempData["ThongBao"] = "⚠️ Bạn cần đăng nhập tài khoản khách hàng để thêm giỏ hàng!";
                return RedirectToAction("DangNhap", "Home");
            }
            List<string> gioHang = Session["GioHang"] as List<string>;
            if (gioHang == null)
                gioHang = new List<string>();

            if (!gioHang.Contains(masp))
                gioHang.Add(masp);

            Session["GioHang"] = gioHang;

            TempData["ThongBao"] = "Đã thêm sản phẩm vào giỏ hàng 🛒";
            if (Request.UrlReferrer != null)
            {
                return Redirect(Request.UrlReferrer.ToString());
            }
            return RedirectToAction("Index");
        }

        public ActionResult ThemYeuThich(string masp)
        {
            if (Session["TaiKhoan"] == null || Session["VaiTro"] == null || Session["VaiTro"].ToString() != "User")
            {
                TempData["ThongBao"] = "⚠️ Bạn cần đăng nhập tài khoản khách hàng để thêm yêu thích!";
                return RedirectToAction("DangNhap", "Home");
            }
            if (Session["YeuThich"] == null)
                Session["YeuThich"] = new List<string>();

            var listYeuThich = (List<string>)Session["YeuThich"];

            if (listYeuThich.Contains(masp))
            {
                listYeuThich.Remove(masp);
                TempData["ThongBao"] = "💔 Đã xóa sản phẩm khỏi danh sách yêu thích!";
            }
            else
            {
                listYeuThich.Add(masp);
                TempData["ThongBao"] = "❤️ Đã thêm sản phẩm vào danh sách yêu thích!";
            }

            Session["YeuThich"] = listYeuThich;
            return RedirectToAction("YeuThich");
        }

        [HttpPost]
        public ActionResult XacNhanMua(string HoTen, string SDT, string DiaChi, string[] chon)
        {
            string maKH = Session["MaKH"] != null ? Session["MaKH"].ToString() : null;

            if (string.IsNullOrEmpty(maKH))
            {
                TempData["ThongBao"] = "⚠️ Vui lòng đăng nhập tài khoản khách hàng để xác nhận mua hàng.";
                return RedirectToAction("DangNhap", "Home");
            }

            if (chon == null || chon.Length == 0)
            {
                TempData["ThongBao"] = "Bạn chưa chọn sản phẩm nào trong giỏ hàng.";
                return RedirectToAction("GioHang");
            }

            var ds = DATA.SANPHAMs.Where(sp => chon.Contains(sp.MaSP)).ToList();
            if (ds == null || ds.Count == 0)
            {
                TempData["ThongBao"] = "Không tìm thấy sản phẩm hợp lệ trong giỏ hàng.";
                return RedirectToAction("GioHang");
            }

            using (var db = DATA)
            {
                string firstMaSP = ds.FirstOrDefault().MaSP;

                var dh = new DONHANG
                {
                    MaKH = maKH,
                    MaSP = firstMaSP,
                    HoTen = HoTen,
                    SDT = SDT,
                    DiaChi = DiaChi,
                    NgayDat = DateTime.Now,
                    PhiVanChuyen = 30000
                };
                db.DONHANGs.Add(dh);
                db.SaveChanges();

                decimal tongTien = 0;

                foreach (var sp in ds)
                {
                    decimal gia = sp.GiaGiam.HasValue ? sp.GiaGiam.Value : sp.GiaGoc.Value;

                    var ctdh = new CHITIETDONHANG
                    {
                        MaDonHang = dh.MaDonHang,
                        MaSP = sp.MaSP,
                        SoLuong = 1,
                        DonGia = gia
                    };

                    db.CHITIETDONHANGs.Add(ctdh);
                    tongTien += gia;
                }

                decimal phiVanChuyen = dh.PhiVanChuyen.HasValue ? dh.PhiVanChuyen.Value : 0;
                dh.TongTien = tongTien + phiVanChuyen;

                db.SaveChanges();

                List<string> gioHang = Session["GioHang"] as List<string> ?? new List<string>();
                foreach (var ma in chon)
                {
                    gioHang.Remove(ma);
                }
                Session["GioHang"] = gioHang;


                ViewBag.DaMua = ds;
                ViewBag.ThongBao = "Mua hàng thành công!";
                ViewBag.TamTinh = tongTien;
                ViewBag.PhiShip = dh.PhiVanChuyen;
                ViewBag.TongCong = dh.TongTien;
            }

            return View("XacNhanMua");
        }

        [HttpPost]
        public ActionResult ThaoTacGioHang(string[] chon, string action)
        {
            List<string> gioHang = Session["GioHang"] as List<string>;
            if (gioHang == null) gioHang = new List<string>();

            List<SANPHAM> dsChon;
            if (chon != null && chon.Length > 0)
            {
                dsChon = DATA.SANPHAMs
                    .Where(sp => gioHang.Contains(sp.MaSP) && chon.Contains(sp.MaSP))
                    .ToList();
            }
            else
            {
                dsChon = new List<SANPHAM>();
            }

            if (!dsChon.Any())
            {
                ViewBag.ThongBao = "Bạn chưa chọn sản phẩm nào.";
                return View("GioHang", DATA.SANPHAMs.Where(sp => gioHang.Contains(sp.MaSP)).ToList());
            }

            if (action == "tinhTong")
            {
                ViewBag.Tong = dsChon.Sum(sp => (decimal)(sp.GiaGiam.HasValue ? sp.GiaGiam.Value : sp.GiaGoc.Value));
                ViewBag.HanhDong = "tinhTong";
            }
            else if (action == "muaHang")
            {
                ViewBag.DaChon = dsChon;
                ViewBag.HanhDong = "muaHang";

                decimal tamTinh = dsChon.Sum(sp => (decimal)(sp.GiaGiam.HasValue ? sp.GiaGiam.Value : sp.GiaGoc.Value));
                decimal phiShip = 30000;
                decimal tong = tamTinh + phiShip;

                ViewBag.TamTinh = tamTinh;
                ViewBag.PhiShip = phiShip;
                ViewBag.TongCong = tong;
            }

            return View("GioHang", DATA.SANPHAMs.Where(sp => gioHang.Contains(sp.MaSP)).ToList());
        }
    }
}