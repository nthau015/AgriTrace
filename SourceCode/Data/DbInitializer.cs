using AgriTraceSystem.Models;
using AgriTraceSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID(N'dbo.UserScanHistories', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[UserScanHistories] (
                        [ScanHistoryId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        [UserId]        NVARCHAR(450)     NOT NULL,
                        [BatchId]       INT               NOT NULL,
                        [QRCodeId]      INT               NULL,
                        [QRToken]       NVARCHAR(100)     NULL,
                        [ScannedAt]     DATETIME2         NOT NULL DEFAULT SYSDATETIME(),
                        CONSTRAINT [FK_UserScanHistories_Users]        FOREIGN KEY ([UserId])   REFERENCES [dbo].[Users]([UserId]) ON DELETE CASCADE,
                        CONSTRAINT [FK_UserScanHistories_Batches]      FOREIGN KEY ([BatchId])  REFERENCES [dbo].[Batches]([BatchId]) ON DELETE CASCADE,
                        CONSTRAINT [FK_UserScanHistories_BatchQRCodes] FOREIGN KEY ([QRCodeId]) REFERENCES [dbo].[BatchQRCodes]([QRCodeId])
                    );
                END");
        }

        if (await db.ProductCategories.AnyAsync())
        {
            await EnsureConsumerOrganizationAsync(db);
            return;
        }

        var defaultPwd = PasswordHelper.HashPassword("123456");

        // 1. Nhóm ngành hàng nông sản
        var catFruit = new ProductCategory
        {
            CategoryName = "Trái cây đặc sản vùng miền",
            Description = "Các loại trái cây chủ lực đạt chứng nhận VietGAP, GlobalGAP và OCOP xuất khẩu."
        };
        var catVeg = new ProductCategory
        {
            CategoryName = "Rau củ sạch & Thủy canh",
            Description = "Rau ăn lá, củ quả canh tác nhà màng công nghệ cao, kiểm soát dư lượng BVTV nghiêm ngặt."
        };
        var catGrain = new ProductCategory
        {
            CategoryName = "Ngũ cốc & Lúa gạo hữu cơ",
            Description = "Lúa gạo đặc sản ST25, ngô ngọt hữu cơ và các loại hạt dinh dưỡng định danh theo lô."
        };
        var catProcessed = new ProductCategory
        {
            CategoryName = "Nông sản sơ chế & Chế biến",
            Description = "Nông sản chế biến sâu từ vùng nguyên liệu chuẩn hóa theo tiêu chuẩn ISO 22000."
        };

        db.ProductCategories.AddRange(catFruit, catVeg, catGrain, catProcessed);
        await db.SaveChangesAsync();

        // 2. Doanh nghiệp, Hợp tác xã & Đơn vị liên kết
        var orgBenTre = new Organization
        {
            OrganizationName = "HTX Nông nghiệp Bưởi Da Xanh Bến Tre",
            OrganizationType = "Cơ sở sản xuất",
            Address = "Ấp Mỹ An, Xã Mỹ Thạnh An, TP. Bến Tre, Tỉnh Bến Tre",
            PhoneNumber = "0275382910",
            Email = "lienhe@buoidaxanhbentre.vn",
            Description = "Hợp tác xã canh tác 85ha bưởi da xanh đạt chuẩn VietGAP và OCOP 4 sao, áp dụng quy trình số hóa nhật ký điện tử theo từng lô thu hoạch.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-18)
        };
        var orgVungMay = new Organization
        {
            OrganizationName = "HTX Nông Sản Hữu Cơ Vũ Hòa - Bình Thuận",
            OrganizationType = "Cơ sở sản xuất",
            Address = "Xã Vũ Hòa, Huyện Đức Linh, Tỉnh Bình Thuận",
            PhoneNumber = "0252368912",
            Email = "info@nongsanvuhoa.vn",
            Description = "Đơn vị chuyên canh ngô ngọt tím đỏ hữu cơ, thanh long và dưa lưới theo tiêu chuẩn VietGAP phục vụ chuỗi siêu thị toàn quốc.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-14)
        };
        var orgDaLat = new Organization
        {
            OrganizationName = "Nông trại Công nghệ cao Đà Lạt EcoFarm",
            OrganizationType = "Cơ sở sản xuất",
            Address = "Phường 11, TP. Đà Lạt, Tỉnh Lâm Đồng",
            PhoneNumber = "0263391588",
            Email = "contact@dalatecofarm.vn",
            Description = "Hệ thống nhà màng IoT thông minh chuyên trồng dưa lưới Nhật Bản, dâu tây Hana và rau thủy canh đạt chuẩn GlobalGAP.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-12)
        };
        var orgVietPack = new Organization
        {
            OrganizationName = "Trung tâm Sơ chế & Đóng gói Nông sản Việt Pack",
            OrganizationType = "Cơ sở đóng gói",
            Address = "KCN Tân Phú Trung, Huyện Củ Chi, TP. Hồ Chí Minh",
            PhoneNumber = "0283796511",
            Email = "vanhanh@vietpack.com.vn",
            Description = "Dây chuyền rửa ozone, bảo quản lạnh, đóng gói khí biến đổi MAP và cấp phát tem truy xuất nguồn gốc chuẩn GS1.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-15)
        };
        var orgVietCert = new Organization
        {
            OrganizationName = "Trung tâm Kiểm nghiệm & Chứng nhận Nông sản VietCert",
            OrganizationType = "Đơn vị kiểm định",
            Address = "Số 298 Cầu Diễn, Quận Bắc Từ Liêm, TP. Hà Nội",
            PhoneNumber = "0243765512",
            Email = "kiemnghiem@vietcert.vn",
            Description = "Phòng thử nghiệm đạt chuẩn ISO/IEC 17025 thực hiện phân tích dư lượng thuốc BVTV, kim loại nặng, vi sinh và chứng nhận VietGAP/GlobalGAP.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-24)
        };
        var orgWinMart = new Organization
        {
            OrganizationName = "Hệ thống Siêu thị WinMart+ Miền Bắc",
            OrganizationType = "Nhà phân phối",
            Address = "KĐT Vinhomes Riverside, Quận Long Biên, TP. Hà Nội",
            PhoneNumber = "0247106686",
            Email = "thumua@winmart.vn",
            Description = "Hệ thống bán lẻ hiện đại phân phối nông sản an toàn có mã QR minh bạch nguồn gốc xuất xứ tại toàn bộ điểm bán.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-20)
        };
        var orgBacTom = new Organization
        {
            OrganizationName = "Chuỗi Cửa hàng Thực phẩm Sạch Bác Tôm",
            OrganizationType = "Nhà phân phối",
            Address = "Số 6 Nguyễn Công Trứ, Quận Hai Bà Trưng, TP. Hà Nội",
            PhoneNumber = "0911008006",
            Email = "cungung@bactom.vn",
            Description = "Hệ thống bán lẻ thực phẩm hữu cơ và thuận tự nhiên kiểm soát 100% lô hàng bằng nhật ký điện tử trực tuyến.",
            IsActive = true,
            CreatedAt = DateTime.Now.AddMonths(-16)
        };

        db.Organizations.AddRange(orgBenTre, orgVungMay, orgDaLat, orgVietPack, orgVietCert, orgWinMart, orgBacTom);
        await db.SaveChangesAsync();

        var consumerOrg = await EnsureConsumerOrganizationAsync(db);

        // 3. Tài khoản nhân sự theo vai trò doanh nghiệp & khách hàng
        var uAdmin = new AppUser
        {
            UserId = "a1000001-8936-4000-a001-000000000001",
            FullName = "Nguyễn Minh Quân",
            Email = "admin@agritrace.vn",
            PhoneNumber = "0903112233",
            PasswordHash = defaultPwd,
            Role = "Admin",
            IsActive = true,
            OrganizationId = orgBenTre.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-6)
        };
        var uProducer1 = new AppUser
        {
            UserId = "a1000002-8936-4000-a001-000000000002",
            FullName = "Lê Văn Thành",
            Email = "sanxuat@agritrace.vn",
            PhoneNumber = "0914223344",
            PasswordHash = defaultPwd,
            Role = "Producer",
            IsActive = true,
            OrganizationId = orgVungMay.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-5)
        };
        var uPackager = new AppUser
        {
            UserId = "a1000003-8936-4000-a001-000000000003",
            FullName = "Đặng Hoàng Nam",
            Email = "donggoi@agritrace.vn",
            PhoneNumber = "0938334455",
            PasswordHash = defaultPwd,
            Role = "Packager",
            IsActive = true,
            OrganizationId = orgVietPack.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-5)
        };
        var uInspector = new AppUser
        {
            UserId = "a1000004-8936-4000-a001-000000000004",
            FullName = "Trần Thu Hà",
            Email = "kiemdinh@agritrace.vn",
            PhoneNumber = "0979445566",
            PasswordHash = defaultPwd,
            Role = "Inspector",
            IsActive = true,
            OrganizationId = orgVietCert.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-5)
        };
        var uDistributor = new AppUser
        {
            UserId = "a1000005-8936-4000-a001-000000000005",
            FullName = "Phạm Đức Anh",
            Email = "phanphoi@agritrace.vn",
            PhoneNumber = "0982556677",
            PasswordHash = defaultPwd,
            Role = "Distributor",
            IsActive = true,
            OrganizationId = orgWinMart.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-5)
        };
        var uProducerEco = new AppUser
        {
            UserId = "a1000006-8936-4000-a001-000000000006",
            FullName = "Vũ Thị Mai",
            Email = "kythuat@dalatecofarm.vn",
            PhoneNumber = "0918667788",
            PasswordHash = defaultPwd,
            Role = "Producer",
            IsActive = true,
            OrganizationId = orgDaLat.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-4)
        };
        var uCustomerDemo = new AppUser
        {
            UserId = "c1000001-8936-4000-c001-000000000001",
            FullName = "Nguyễn Lan Anh",
            Email = "khachhang@agritrace.vn",
            PhoneNumber = "0912345678",
            PasswordHash = defaultPwd,
            Role = "Customer",
            IsActive = true,
            OrganizationId = consumerOrg.OrganizationId,
            CreatedAt = DateTime.Now.AddMonths(-2)
        };

        db.Users.AddRange(uAdmin, uProducer1, uPackager, uInspector, uDistributor, uProducerEco, uCustomerDemo);
        await db.SaveChangesAsync();

        // 4. Danh mục sản phẩm nông sản
        var prodBuoi = new Product
        {
            ProductName = "Bưởi Da Xanh Ruột Hồng Bến Tre",
            Description = "Bưởi da xanh đặc sản vùng phù sa sông Tiền, vỏ mỏng, tép hồng đỏ giòn ngọt thanh, không hạt. Canh tác hữu cơ vi sinh theo tiêu chuẩn VietGAP.",
            Unit = "Kg",
            ImageUrl = "/images/products/buoi-da-xanh.svg",
            IsActive = true,
            CategoryId = catFruit.CategoryId,
            ReferencePrice = 65000,
            CertificationStandard = "VietGAP • OCOP 4 Sao",
            StorageGuide = "Bảo quản nơi khô thoáng 18°C - 25°C, sử dụng tốt nhất trong 30 ngày từ ngày thu hoạch."
        };
        var prodNgoDo = new Product
        {
            ProductName = "Ngô Ngọt Đỏ Hữu Cơ Vũ Hòa",
            Description = "Giống ngô ngọt tím đỏ giàu hoạt chất chống oxy hóa Anthocyanin, bắp đều, hạt mọng vị ngọt thanh tự nhiên, có thể dùng tươi hoặc hấp cách thủy.",
            Unit = "Kg",
            ImageUrl = "/images/products/ngo-ngot-do.svg",
            IsActive = true,
            CategoryId = catGrain.CategoryId,
            ReferencePrice = 55000,
            CertificationStandard = "VietGAP • Hữu cơ",
            StorageGuide = "Bảo quản ngăn mát 4°C - 8°C, sử dụng trong vòng 7 - 10 ngày."
        };
        var prodDuaLuoi = new Product
        {
            ProductName = "Dưa Lưới Ichiba Nhà Màng Đà Lạt",
            Description = "Dưa lưới giống Nhật Bản trồng trên giá thể xơ dừa tưới nhỏ giọt tự động, vân lưới đều, thịt quả cam dày giòn, độ ngọt 15 - 17 Brix.",
            Unit = "Kg",
            ImageUrl = "/images/products/dua-luoi.svg",
            IsActive = true,
            CategoryId = catFruit.CategoryId,
            ReferencePrice = 89000,
            CertificationStandard = "GlobalGAP",
            StorageGuide = "Để nhiệt độ phòng 1 - 2 ngày cho dậy hương thơm, sau đó giữ mát 5°C - 10°C."
        };
        var prodSauRieng = new Product
        {
            ProductName = "Sầu Riêng Ri6 Chín Cây Xuất Khẩu",
            Description = "Sầu riêng Ri6 cơm vàng hạt lép, vị béo đậm đà, thu hoạch đúng độ chín sinh lý từ vùng trồng được cấp mã số xuất khẩu chính ngạch.",
            Unit = "Kg",
            ImageUrl = "/images/products/sau-rieng.svg",
            IsActive = true,
            CategoryId = catFruit.CategoryId,
            ReferencePrice = 145000,
            CertificationStandard = "GlobalGAP • Mã vùng trồng XK",
            StorageGuide = "Bảo quản thoáng mát, tách múi cấp đông -18°C nếu bảo quản dài ngày."
        };
        var prodDauTay = new Product
        {
            ProductName = "Dâu Tây Hana Cao Cấp Đà Lạt",
            Description = "Dâu tây trồng giàn cao công nghệ nhà kính, kiểm soát sâu bệnh bằng thiên địch sinh học, quả mọng đỏ, hương thơm tự nhiên.",
            Unit = "Hộp 500g",
            ImageUrl = "/images/products/dau-tay.svg",
            IsActive = true,
            CategoryId = catFruit.CategoryId,
            ReferencePrice = 165000,
            CertificationStandard = "VietGAP",
            StorageGuide = "Giữ lạnh 2°C - 5°C, rửa nhẹ dưới vòi nước ngay trước khi dùng."
        };
        var prodRauCai = new Product
        {
            ProductName = "Cải Bó Xôi Thủy Canh Đà Lạt",
            Description = "Rau chân vịt giàu sắt và vitamin, trồng thủy canh hồi lưu trong nhà màng khép kín tại Lâm Đồng.",
            Unit = "Kg",
            ImageUrl = "/images/products/cai-bo-xoi.svg",
            IsActive = true,
            CategoryId = catVeg.CategoryId,
            ReferencePrice = 48000,
            CertificationStandard = "VietGAP",
            StorageGuide = "Bảo quản lạnh liên tục 2°C - 6°C trong bao bì chuyên dụng."
        };
        var prodXoai = new Product
        {
            ProductName = "Xoài Cát Hòa Lộc Tuyển Chọn",
            Description = "Xoài cát Hòa Lộc thịt mịn ít xơ, hương thơm đặc trưng, bao trái sinh học từ giai đoạn trái non.",
            Unit = "Kg",
            ImageUrl = "/images/products/xoai-cat.svg",
            IsActive = true,
            CategoryId = catFruit.CategoryId,
            ReferencePrice = 78000,
            CertificationStandard = "VietGAP • OCOP 4 Sao",
            StorageGuide = "Bảo quản nơi thoáng mát 15°C - 22°C, tránh va đập mạnh."
        };
        var prodGao = new Product
        {
            ProductName = "Gạo Thơm ST25 Lúa Tôm Hữu Cơ",
            Description = "Gạo ST25 canh tác luân canh trên vùng đất nuôi tôm sinh thái, hạt gạo dài trắng trong, cơm dẻo thơm tự nhiên.",
            Unit = "Túi 5Kg",
            ImageUrl = "/images/products/gao-st25.svg",
            IsActive = true,
            CategoryId = catGrain.CategoryId,
            ReferencePrice = 195000,
            CertificationStandard = "OCOP 5 Sao • Hữu cơ",
            StorageGuide = "Đậy kín sau khi mở bao bì, bảo quản nơi khô ráo."
        };

        db.Products.AddRange(prodBuoi, prodNgoDo, prodDuaLuoi, prodSauRieng, prodDauTay, prodRauCai, prodXoai, prodGao);
        await db.SaveChangesAsync();

        // 5. Lô sản xuất định danh
        var batchBuoi = new Batch
        {
            BatchCode = "LOT-BDX-261101",
            ProductId = prodBuoi.ProductId,
            ProducerId = orgBenTre.OrganizationId,
            CreatedBy = uAdmin.UserId,
            ProductionDate = DateTime.Now.AddDays(-115),
            ExpectedHarvestDate = DateTime.Now.AddDays(-6),
            HarvestDate = DateTime.Now.AddDays(-6),
            InitialQuantity = 2500m,
            Unit = "Kg",
            OriginDescription = "Phân khu A2 - Xã Mỹ Thạnh An, TP. Bến Tre • Mã số vùng trồng: VN-BTOR-0082",
            Status = "Đang phân phối",
            CreatedAt = DateTime.Now.AddDays(-115)
        };

        var batchNgo = new Batch
        {
            BatchCode = "LOT-NND-261102",
            ProductId = prodNgoDo.ProductId,
            ProducerId = orgVungMay.OrganizationId,
            CreatedBy = uProducer1.UserId,
            ProductionDate = DateTime.Now.AddDays(-68),
            ExpectedHarvestDate = DateTime.Now.AddDays(-4),
            HarvestDate = DateTime.Now.AddDays(-4),
            InitialQuantity = 1800m,
            Unit = "Kg",
            OriginDescription = "Khu canh tác hữu cơ B4 - Huyện Đức Linh, Bình Thuận • Mã vùng trồng: VN-BTHU-0145",
            Status = "Đang phân phối",
            CreatedAt = DateTime.Now.AddDays(-68)
        };

        var batchDuaLuoi = new Batch
        {
            BatchCode = "LOT-DL-261103",
            ProductId = prodDuaLuoi.ProductId,
            ProducerId = orgDaLat.OrganizationId,
            CreatedBy = uProducerEco.UserId,
            ProductionDate = DateTime.Now.AddDays(-75),
            ExpectedHarvestDate = DateTime.Now.AddDays(-2),
            HarvestDate = DateTime.Now.AddDays(-2),
            InitialQuantity = 1200m,
            Unit = "Kg",
            OriginDescription = "Nhà màng IoT số 03 - Phường 11, TP. Đà Lạt • Mã nhà xưởng: DL-EF-03",
            Status = "Đạt kiểm định",
            CreatedAt = DateTime.Now.AddDays(-75)
        };

        var batchSauRieng = new Batch
        {
            BatchCode = "LOT-SR-261104",
            ProductId = prodSauRieng.ProductId,
            ProducerId = orgBenTre.OrganizationId,
            CreatedBy = uAdmin.UserId,
            ProductionDate = DateTime.Now.AddDays(-105),
            ExpectedHarvestDate = DateTime.Now.AddDays(-1),
            HarvestDate = DateTime.Now.AddDays(-1),
            InitialQuantity = 3200m,
            Unit = "Kg",
            OriginDescription = "Vùng liên kết Chợ Lách, Tỉnh Bến Tre • Mã vùng trồng XK: VN-BTOR-0219",
            Status = "Đã đóng gói",
            CreatedAt = DateTime.Now.AddDays(-105)
        };

        var batchDauTay = new Batch
        {
            BatchCode = "LOT-DT-261105",
            ProductId = prodDauTay.ProductId,
            ProducerId = orgDaLat.OrganizationId,
            CreatedBy = uProducerEco.UserId,
            ProductionDate = DateTime.Now.AddDays(-45),
            ExpectedHarvestDate = DateTime.Now.AddDays(12),
            HarvestDate = null,
            InitialQuantity = 600m,
            Unit = "Hộp 500g",
            OriginDescription = "Nhà kính giàn cao B1 - Đà Lạt EcoFarm, Phường 11, TP. Đà Lạt",
            Status = "Đang canh tác",
            CreatedAt = DateTime.Now.AddDays(-45)
        };

        var batchRauRecall = new Batch
        {
            BatchCode = "LOT-CBX-261106",
            ProductId = prodRauCai.ProductId,
            ProducerId = orgDaLat.OrganizationId,
            CreatedBy = uProducerEco.UserId,
            ProductionDate = DateTime.Now.AddDays(-35),
            ExpectedHarvestDate = DateTime.Now.AddDays(-5),
            HarvestDate = DateTime.Now.AddDays(-5),
            InitialQuantity = 450m,
            Unit = "Kg",
            OriginDescription = "Khu thủy canh C2 - Đà Lạt EcoFarm, Phường 11, TP. Đà Lạt",
            Status = "Đang thu hồi",
            CreatedAt = DateTime.Now.AddDays(-35)
        };

        db.Batches.AddRange(batchBuoi, batchNgo, batchDuaLuoi, batchSauRieng, batchDauTay, batchRauRecall);
        await db.SaveChangesAsync();

        // 6. Nhật ký sản xuất điện tử
        db.CultivationRecords.AddRange(
            new CultivationRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uAdmin.UserId,
                ActivityType = "Bón phân hữu cơ vi sinh đợt 1",
                ActivityDate = DateTime.Now.AddDays(-100),
                MaterialsUsed = "Phân hữu cơ trùn quế (3kg/gốc) + Chế phẩm nấm đối kháng Trichoderma",
                Description = "Bón thúc sau đậu trái non kết hợp tưới ẩm nhỏ giọt quanh tán.",
                Notes = "Độ ẩm đất 68%, cây sinh trưởng đồng đều."
            },
            new CultivationRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uAdmin.UserId,
                ActivityType = "Tuyển trái & Bao trái sinh học",
                ActivityDate = DateTime.Now.AddDays(-75),
                MaterialsUsed = "Túi bao trái chuyên dụng 2 lớp chống tia UV và côn trùng (1.900 túi)",
                Description = "Tuyển chọn trái đạt chuẩn trên cành cấp 2, bao kín để bảo vệ tự nhiên không dùng thuốc hóa học.",
                Notes = "Hoàn thành 100% diện tích phân khu A2."
            },
            new CultivationRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uAdmin.UserId,
                ActivityType = "Phun thảo mộc sinh học phòng dịch hại",
                ActivityDate = DateTime.Now.AddDays(-40),
                MaterialsUsed = "Tinh dầu Neem hữu cơ + Dịch chiết tỏi ớt gừng lên men",
                Description = "Phòng nhện đỏ và bọ trĩ bằng chế phẩm sinh học, thời gian cách ly trước thu hoạch trên 30 ngày.",
                Notes = "Đảm bảo an toàn sinh học VietGAP."
            },
            new CultivationRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uAdmin.UserId,
                ActivityType = "Kiểm tra độ Brix trước thu hoạch",
                ActivityDate = DateTime.Now.AddDays(-8),
                MaterialsUsed = "Khúc xạ kế quang học Atago PAL-1",
                Description = "Lấy mẫu ngẫu nhiên 15 quả tại vườn, độ ngọt trung bình đạt 11.8 Brix.",
                Notes = "Đạt tiêu chuẩn thu hoạch thương phẩm."
            },
            new CultivationRecord
            {
                BatchId = batchNgo.BatchId,
                PerformedBy = uProducer1.UserId,
                ActivityType = "Làm đất & Xuống giống F1",
                ActivityDate = DateTime.Now.AddDays(-68),
                MaterialsUsed = "Hạt giống Ngô ngọt đỏ F1 (8kg) + Vôi nông nghiệp xử lý đất",
                Description = "Lên luống cao 25cm, vận hành hệ thống dây tưới nhỏ giọt dọc hàng.",
                Notes = "Tỷ lệ nảy mầm đạt 97%."
            },
            new CultivationRecord
            {
                BatchId = batchNgo.BatchId,
                PerformedBy = uProducer1.UserId,
                ActivityType = "Bón thúc giai đoạn trỗ cờ",
                ActivityDate = DateTime.Now.AddDays(-35),
                MaterialsUsed = "Đạm cá thủy phân hữu cơ + Kali sinh học",
                Description = "Châm phân tự động qua hệ thống tưới giúp hạt ngô vào sữa đều.",
                Notes = "Cây khỏe, không nhiễm sâu đục thân."
            },
            new CultivationRecord
            {
                BatchId = batchDuaLuoi.BatchId,
                PerformedBy = uProducerEco.UserId,
                ActivityType = "Thụ phấn ong mật & Tuyển trái",
                ActivityDate = DateTime.Now.AddDays(-42),
                MaterialsUsed = "Ong mật thụ phấn tự nhiên trong nhà màng + Dây treo giá thể",
                Description = "Giữ lại 1 quả chuẩn nhất ở nách lá 10 - 12 trên mỗi thân dây.",
                Notes = "Nhiệt độ nhà màng 26°C, EC 2.4 mS/cm."
            },
            new CultivationRecord
            {
                BatchId = batchDauTay.BatchId,
                PerformedBy = uProducerEco.UserId,
                ActivityType = "Thả thiên địch kiểm soát nhện đỏ",
                ActivityDate = DateTime.Now.AddDays(-15),
                MaterialsUsed = "Thiên địch bắt mồi sinh học Koppert Spidex",
                Description = "Bảo vệ giàn dâu tây giai đoạn ra hoa đậu quả không dùng hóa chất.",
                Notes = "Dự kiến thu hoạch lứa đầu sau 12 ngày."
            },
            new CultivationRecord
            {
                BatchId = batchRauRecall.BatchId,
                PerformedBy = uProducerEco.UserId,
                ActivityType = "Vận hành dinh dưỡng thủy canh hồi lưu",
                ActivityDate = DateTime.Now.AddDays(-20),
                MaterialsUsed = "Dung dịch dinh dưỡng thủy canh chuẩn AB (pH 6.0, TDS 1100 ppm)",
                Description = "Tuần hoàn tự động và chuyển sang nước RO tinh khiết 3 ngày trước thu hoạch.",
                Notes = "Đạt chuẩn tại nhà màng sản xuất."
            }
        );

        // 7. Hồ sơ thu hoạch
        db.HarvestRecords.AddRange(
            new HarvestRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uAdmin.UserId,
                HarvestDate = DateTime.Now.AddDays(-6),
                Quantity = 2420m,
                Unit = "Kg",
                Notes = "Thu hái khung giờ 06:00 - 10:00, cắt chừa cuống 3cm, lót xốp chống va đập khi tập kết."
            },
            new HarvestRecord
            {
                BatchId = batchNgo.BatchId,
                PerformedBy = uProducer1.UserId,
                HarvestDate = DateTime.Now.AddDays(-4),
                Quantity = 1750m,
                Unit = "Kg",
                Notes = "Thu hoạch ở ngày thứ 19 sau phun râu, hạ nhiệt sơ bộ tại trạm thu gom."
            },
            new HarvestRecord
            {
                BatchId = batchDuaLuoi.BatchId,
                PerformedBy = uProducerEco.UserId,
                HarvestDate = DateTime.Now.AddDays(-2),
                Quantity = 1180m,
                Unit = "Kg",
                Notes = "Cắt cuống chữ T, độ ngọt đo thực tế đạt 16.2 Brix."
            },
            new HarvestRecord
            {
                BatchId = batchSauRieng.BatchId,
                PerformedBy = uAdmin.UserId,
                HarvestDate = DateTime.Now.AddDays(-1),
                Quantity = 3150m,
                Unit = "Kg",
                Notes = "Phân loại trái từ 2.2kg - 3.8kg đạt tiêu chuẩn xuất khẩu."
            },
            new HarvestRecord
            {
                BatchId = batchRauRecall.BatchId,
                PerformedBy = uProducerEco.UserId,
                HarvestDate = DateTime.Now.AddDays(-5),
                Quantity = 435m,
                Unit = "Kg",
                Notes = "Thu hoạch sáng sớm, rễ trắng sạch."
            }
        );

        // 8. Sơ chế & Đóng gói
        db.PackagingRecords.AddRange(
            new PackagingRecord
            {
                BatchId = batchBuoi.BatchId,
                PerformedBy = uPackager.UserId,
                PackagingDate = DateTime.Now.AddDays(-5),
                PackageType = "Túi lưới sinh học & Thùng Carton 6 quả (10Kg/thùng)",
                Quantity = 2400,
                PackageCount = 240,
                Notes = "Rửa ozone khử khuẩn bề mặt, sấy khô gió mát, dán tem truy xuất nguồn gốc từng quả và thùng."
            },
            new PackagingRecord
            {
                BatchId = batchNgo.BatchId,
                PerformedBy = uPackager.UserId,
                PackagingDate = DateTime.Now.AddDays(-3),
                PackageType = "Khay màng bọc hút chân không (2 bắp/khay, 20 khay/thùng)",
                Quantity = 1720,
                PackageCount = 144,
                Notes = "Đóng gói phòng lạnh 12°C, dán tem QR định danh lô trên mặt khay."
            },
            new PackagingRecord
            {
                BatchId = batchDuaLuoi.BatchId,
                PerformedBy = uPackager.UserId,
                PackagingDate = DateTime.Now.AddDays(-1),
                PackageType = "Hộp Carton có quai xách kèm lưới xốp bảo vệ (4 quả/thùng)",
                Quantity = 1160,
                PackageCount = 190,
                Notes = "Dán tem niêm phong chống giả kèm mã định danh lô."
            },
            new PackagingRecord
            {
                BatchId = batchSauRieng.BatchId,
                PerformedBy = uPackager.UserId,
                PackagingDate = DateTime.Now.AddHours(-18),
                PackageType = "Thùng Carton 5 lớp chống ẩm xuất khẩu (15Kg/thùng)",
                Quantity = 3105,
                PackageCount = 207,
                Notes = "Đã đóng gói hoàn tất, chờ kết quả kiểm nghiệm trước xuất kho."
            },
            new PackagingRecord
            {
                BatchId = batchRauRecall.BatchId,
                PerformedBy = uPackager.UserId,
                PackagingDate = DateTime.Now.AddDays(-5),
                PackageType = "Túi OPP khí biến đổi MAP (300g/túi)",
                Quantity = 420,
                PackageCount = 1400,
                Notes = "Đóng gói lạnh tại xưởng sơ chế."
            }
        );

        // 9. Mã tem QR truy xuất nguồn gốc chuẩn GS1 / Quốc gia
        db.BatchQRCodes.AddRange(
            new BatchQRCode
            {
                BatchId = batchBuoi.BatchId,
                CreatedBy = uPackager.UserId,
                QRToken = "VN-AT-893601",
                QRUrl = "/Trace/Batch/VN-AT-893601",
                CreatedAt = DateTime.Now.AddDays(-5),
                IsActive = true,
                ScanCount = 342
            },
            new BatchQRCode
            {
                BatchId = batchNgo.BatchId,
                CreatedBy = uPackager.UserId,
                QRToken = "VN-AT-893602",
                QRUrl = "/Trace/Batch/VN-AT-893602",
                CreatedAt = DateTime.Now.AddDays(-3),
                IsActive = true,
                ScanCount = 215
            },
            new BatchQRCode
            {
                BatchId = batchDuaLuoi.BatchId,
                CreatedBy = uPackager.UserId,
                QRToken = "VN-AT-893603",
                QRUrl = "/Trace/Batch/VN-AT-893603",
                CreatedAt = DateTime.Now.AddDays(-1),
                IsActive = true,
                ScanCount = 89
            },
            new BatchQRCode
            {
                BatchId = batchSauRieng.BatchId,
                CreatedBy = uPackager.UserId,
                QRToken = "VN-AT-893604",
                QRUrl = "/Trace/Batch/VN-AT-893604",
                CreatedAt = DateTime.Now.AddHours(-16),
                IsActive = true,
                ScanCount = 37
            },
            new BatchQRCode
            {
                BatchId = batchRauRecall.BatchId,
                CreatedBy = uPackager.UserId,
                QRToken = "VN-AT-893606",
                QRUrl = "/Trace/Batch/VN-AT-893606",
                CreatedAt = DateTime.Now.AddDays(-5),
                IsActive = true,
                ScanCount = 164
            }
        );

        // 10. Chứng thư & Biên bản kiểm định chất lượng
        var inspBuoi = new QualityInspection
        {
            BatchId = batchBuoi.BatchId,
            InspectorOrganizationId = orgVietCert.OrganizationId,
            InspectorUserId = uInspector.UserId,
            InspectionDate = DateTime.Now.AddDays(-4),
            InspectionType = "Kiểm nghiệm dư lượng BVTV (GC-MS/MS) & Chứng nhận VietGAP",
            Result = "Đạt",
            Details = "Không phát hiện (KPH) 350 hoạt chất thuốc BVTV. Chỉ tiêu kim loại nặng (Pb, Cd, As) và vi sinh vật (E.coli, Salmonella) đạt QCVN 8-2:2011/BYT.",
            AttachmentUrl = "VC-CERT-2026-0812.pdf"
        };
        var inspNgo = new QualityInspection
        {
            BatchId = batchNgo.BatchId,
            InspectorOrganizationId = orgVietCert.OrganizationId,
            InspectorUserId = uInspector.UserId,
            InspectionDate = DateTime.Now.AddDays(-3),
            InspectionType = "Kiểm định An toàn Thực phẩm & Hữu cơ",
            Result = "Đạt",
            Details = "Giống không biến đổi gen (Non-GMO), hàm lượng Nitrat và vi sinh nằm trong ngưỡng an toàn cho phép.",
            AttachmentUrl = "VC-CERT-2026-0845.pdf"
        };
        var inspDua = new QualityInspection
        {
            BatchId = batchDuaLuoi.BatchId,
            InspectorOrganizationId = orgVietCert.OrganizationId,
            InspectorUserId = uInspector.UserId,
            InspectionDate = DateTime.Now.AddDays(-1),
            InspectionType = "Chứng nhận GlobalGAP & Chỉ tiêu thương phẩm",
            Result = "Đạt",
            Details = "Trọng lượng đồng đều 1.4 - 1.6kg/quả, độ ngọt trung bình 16.4 Brix, không tồn dư hóa chất bảo vệ thực vật.",
            AttachmentUrl = "VC-CERT-2026-0901.pdf"
        };
        var inspRauPassInit = new QualityInspection
        {
            BatchId = batchRauRecall.BatchId,
            InspectorOrganizationId = orgVietCert.OrganizationId,
            InspectorUserId = uInspector.UserId,
            InspectionDate = DateTime.Now.AddDays(-5),
            InspectionType = "Kiểm tra nhanh trước xuất xưởng",
            Result = "Đạt",
            Details = "Đạt chỉ tiêu Nitrat và cảm quan tại thời điểm đóng gói.",
            AttachmentUrl = "VC-CERT-2026-0790.pdf"
        };
        var inspRauFailPost = new QualityInspection
        {
            BatchId = batchRauRecall.BatchId,
            InspectorOrganizationId = orgVietCert.OrganizationId,
            InspectorUserId = uInspector.UserId,
            InspectionDate = DateTime.Now.AddDays(-1),
            InspectionType = "Hậu kiểm chuỗi bảo quản lạnh & Vi sinh tại kho phân phối",
            Result = "Không đạt",
            Details = "Sự cố rơ-le nhiệt container lạnh làm nhiệt độ khoang hàng tăng lên 19°C trong quá trình vận chuyển; chỉ tiêu Coliforms vượt ngưỡng cho phép đối với rau ăn tươi.",
            AttachmentUrl = "VC-INS-2026-0918.pdf"
        };

        db.QualityInspections.AddRange(inspBuoi, inspNgo, inspDua, inspRauPassInit, inspRauFailPost);
        await db.SaveChangesAsync();

        // 11. Nhật ký giao dịch & Vận chuyển phân phối
        var trBuoi1 = new BatchTransfer
        {
            BatchId = batchBuoi.BatchId,
            FromOrganizationId = orgBenTre.OrganizationId,
            ToOrganizationId = orgVietPack.OrganizationId,
            ConfirmedBy = uPackager.UserId,
            TransferDate = DateTime.Now.AddDays(-6).AddHours(4),
            ReceivedDate = DateTime.Now.AddDays(-5).AddHours(-2),
            Quantity = 2420m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Xe tải mát chuyên dụng 51C-889.21 vận chuyển từ vùng trồng Bến Tre về trung tâm đóng gói."
        };
        var trBuoi2 = new BatchTransfer
        {
            BatchId = batchBuoi.BatchId,
            FromOrganizationId = orgVietPack.OrganizationId,
            ToOrganizationId = orgWinMart.OrganizationId,
            ConfirmedBy = uDistributor.UserId,
            TransferDate = DateTime.Now.AddDays(-4).AddHours(2),
            ReceivedDate = DateTime.Now.AddDays(-2),
            Quantity = 1600m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Bàn giao 160 thùng (1.600 Kg) kèm chứng thư kiểm định cho Kho trung tâm WinMart+ Long Biên."
        };
        var trBuoi3 = new BatchTransfer
        {
            BatchId = batchBuoi.BatchId,
            FromOrganizationId = orgVietPack.OrganizationId,
            ToOrganizationId = orgBacTom.OrganizationId,
            ConfirmedBy = uDistributor.UserId,
            TransferDate = DateTime.Now.AddDays(-4).AddHours(3),
            ReceivedDate = DateTime.Now.AddDays(-2).AddHours(3),
            Quantity = 800m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Bàn giao 80 thùng (800 Kg) phân phối cho hệ thống cửa hàng Bác Tôm."
        };
        var trNgo1 = new BatchTransfer
        {
            BatchId = batchNgo.BatchId,
            FromOrganizationId = orgVungMay.OrganizationId,
            ToOrganizationId = orgWinMart.OrganizationId,
            ConfirmedBy = uDistributor.UserId,
            TransferDate = DateTime.Now.AddDays(-2),
            ReceivedDate = DateTime.Now.AddDays(-1),
            Quantity = 1200m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Vận chuyển container lạnh 8°C, kẹp chì niêm phong SEAL-9021."
        };
        var trNgo2 = new BatchTransfer
        {
            BatchId = batchNgo.BatchId,
            FromOrganizationId = orgVungMay.OrganizationId,
            ToOrganizationId = orgBacTom.OrganizationId,
            ConfirmedBy = null,
            TransferDate = DateTime.Now.AddHours(-10),
            ReceivedDate = null,
            Quantity = 520m,
            Unit = "Kg",
            Status = "Đang vận chuyển",
            DeliveryNote = "Đang vận chuyển đợt bổ sung 520 Kg về kho Hai Bà Trưng."
        };
        var trRau1 = new BatchTransfer
        {
            BatchId = batchRauRecall.BatchId,
            FromOrganizationId = orgDaLat.OrganizationId,
            ToOrganizationId = orgWinMart.OrganizationId,
            ConfirmedBy = uDistributor.UserId,
            TransferDate = DateTime.Now.AddDays(-4),
            ReceivedDate = DateTime.Now.AddDays(-3),
            Quantity = 270m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Chuyến xe lạnh 49C-332.10 tuyến Đà Lạt - Hà Nội."
        };
        var trRau2 = new BatchTransfer
        {
            BatchId = batchRauRecall.BatchId,
            FromOrganizationId = orgDaLat.OrganizationId,
            ToOrganizationId = orgBacTom.OrganizationId,
            ConfirmedBy = uDistributor.UserId,
            TransferDate = DateTime.Now.AddDays(-4),
            ReceivedDate = DateTime.Now.AddDays(-3),
            Quantity = 150m,
            Unit = "Kg",
            Status = "Đã tiếp nhận",
            DeliveryNote = "Giao cùng chuyến xe lạnh 49C-332.10 tới kho Bác Tôm."
        };

        db.BatchTransfers.AddRange(trBuoi1, trBuoi2, trBuoi3, trNgo1, trNgo2, trRau1, trRau2);
        await db.SaveChangesAsync();

        // 12. Lịch sử chuyển đổi trạng thái
        db.BatchStatusHistories.AddRange(
            new BatchStatusHistory { BatchId = batchBuoi.BatchId, ChangedBy = uAdmin.UserId, OldStatus = null, NewStatus = "Đang canh tác", ChangedAt = DateTime.Now.AddDays(-115), Reason = "Khởi tạo vùng sản xuất và hồ sơ lô canh tác" },
            new BatchStatusHistory { BatchId = batchBuoi.BatchId, ChangedBy = uAdmin.UserId, OldStatus = "Đang canh tác", NewStatus = "Đã thu hoạch", ChangedAt = DateTime.Now.AddDays(-6), Reason = "Hoàn tất thu hoạch 2.420 Kg tại phân khu A2" },
            new BatchStatusHistory { BatchId = batchBuoi.BatchId, ChangedBy = uPackager.UserId, OldStatus = "Đã thu hoạch", NewStatus = "Đã đóng gói", ChangedAt = DateTime.Now.AddDays(-5), Reason = "Đóng gói 240 thùng và kích hoạt tem truy xuất VN-AT-893601" },
            new BatchStatusHistory { BatchId = batchBuoi.BatchId, ChangedBy = uInspector.UserId, OldStatus = "Đã đóng gói", NewStatus = "Đạt kiểm định", ChangedAt = DateTime.Now.AddDays(-4), Reason = "Đạt chứng thư kiểm nghiệm chất lượng VietCert" },
            new BatchStatusHistory { BatchId = batchBuoi.BatchId, ChangedBy = uDistributor.UserId, OldStatus = "Đạt kiểm định", NewStatus = "Đang phân phối", ChangedAt = DateTime.Now.AddDays(-2), Reason = "Tiếp nhận và phân phối tại hệ thống bán lẻ" },

            new BatchStatusHistory { BatchId = batchRauRecall.BatchId, ChangedBy = uProducerEco.UserId, OldStatus = null, NewStatus = "Đang canh tác", ChangedAt = DateTime.Now.AddDays(-35), Reason = "Khởi tạo lô thủy canh C2" },
            new BatchStatusHistory { BatchId = batchRauRecall.BatchId, ChangedBy = uDistributor.UserId, OldStatus = "Đạt kiểm định", NewStatus = "Đang phân phối", ChangedAt = DateTime.Now.AddDays(-3), Reason = "Bàn giao cho hệ thống phân phối" },
            new BatchStatusHistory { BatchId = batchRauRecall.BatchId, ChangedBy = uAdmin.UserId, OldStatus = "Đang phân phối", NewStatus = "Đang thu hồi", ChangedAt = DateTime.Now.AddDays(-1), Reason = "Kích hoạt thu hồi chủ động do sự cố nhiệt độ bảo quản vận chuyển" }
        );

        // 13. Cảnh báo chất lượng
        db.BatchAlerts.AddRange(
            new BatchAlert
            {
                BatchId = batchRauRecall.BatchId,
                CreatedBy = uInspector.UserId,
                InspectionId = inspRauFailPost.InspectionId,
                InspectorOrganizationId = orgVietCert.OrganizationId,
                AlertType = "Sự cố chuỗi bảo quản lạnh",
                Severity = "Khẩn cấp",
                Title = "Sai lệch nhiệt độ bảo quản lạnh lô Cải Bó Xôi LOT-CBX-261106",
                Description = "Kết quả hậu kiểm ghi nhận mẫu lưu kho vượt ngưỡng vi sinh do sự cố làm lạnh trên phương tiện vận chuyển. Đã yêu cầu tạm dừng kinh doanh và thu hồi toàn bộ lô hàng.",
                CreatedAt = DateTime.Now.AddDays(-1),
                Status = "Đang xử lý",
                ResolvedAt = null
            },
            new BatchAlert
            {
                BatchId = batchSauRieng.BatchId,
                CreatedBy = uPackager.UserId,
                InspectionId = null,
                InspectorOrganizationId = null,
                AlertType = "Chờ chứng thư kiểm định",
                Severity = "Trung bình",
                Title = "Lô Sầu Riêng LOT-SR-261104 chờ cập nhật biên bản kiểm nghiệm xuất kho",
                Description = "Đã đóng gói hoàn tất 207 thùng, cần bổ sung chứng thư kiểm nghiệm an toàn thực phẩm trước khi bàn giao vận chuyển.",
                CreatedAt = DateTime.Now.AddHours(-12),
                Status = "Mới phát sinh",
                ResolvedAt = null
            }
        );

        // 14 & 15. Hồ sơ thu hồi & Danh sách điểm bán thu hồi
        var recallRau = new RecallCase
        {
            BatchId = batchRauRecall.BatchId,
            CreatedBy = uAdmin.UserId,
            Reason = "Thu hồi chủ động do sự cố hệ thống làm lạnh trên phương tiện vận chuyển làm ảnh hưởng chất lượng vi sinh sản phẩm rau ăn tươi.",
            StartDate = DateTime.Now.AddHours(-22),
            Status = "Đang thu hồi",
            Notes = "Đã kích hoạt cảnh báo tự động trên mã tem VN-AT-893606 và gửi thông báo thu hồi tới các điểm phân phối."
        };
        db.RecallCases.Add(recallRau);
        await db.SaveChangesAsync();

        db.RecallRecipients.AddRange(
            new RecallRecipient
            {
                RecallId = recallRau.RecallId,
                OrganizationId = orgWinMart.OrganizationId,
                TransferId = trRau1.TransferId,
                AffectedQuantity = 270m,
                Status = "Đã xác nhận thu hồi",
                NotifiedAt = DateTime.Now.AddHours(-22),
                ConfirmedAt = DateTime.Now.AddHours(-18),
                Notes = "Đã rút toàn bộ sản phẩm khỏi quầy kệ và niêm phong tại kho lạnh chờ xử lý."
            },
            new RecallRecipient
            {
                RecallId = recallRau.RecallId,
                OrganizationId = orgBacTom.OrganizationId,
                TransferId = trRau2.TransferId,
                AffectedQuantity = 150m,
                Status = "Đã gửi thông báo",
                NotifiedAt = DateTime.Now.AddHours(-22),
                ConfirmedAt = null,
                Notes = "Đang kiểm đếm số lượng thu hồi thực tế tại các điểm bán lẻ."
            }
        );

        await db.SaveChangesAsync();
    }

    public static async Task<Organization> EnsureConsumerOrganizationAsync(ApplicationDbContext db)
    {
        var org = await db.Organizations.FirstOrDefaultAsync(o => o.OrganizationType == "Khách hàng tiêu dùng");
        if (org == null)
        {
            org = new Organization
            {
                OrganizationName = "Cộng đồng Người tiêu dùng AgriTrace",
                OrganizationType = "Khách hàng tiêu dùng",
                Address = "Hệ thống Truy xuất Nguồn gốc Toàn quốc",
                PhoneNumber = "19006886",
                Email = "cskh@agritrace.vn",
                Description = "Nhóm tài khoản khách hàng tiêu dùng tra cứu và lưu lịch sử quét mã QR nông sản.",
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            db.Organizations.Add(org);
            await db.SaveChangesAsync();
        }
        return org;
    }
}